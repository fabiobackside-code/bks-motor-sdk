using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class PostProcessingTests(PostgreSqlFixture fixture)
{
    private const string Detached = "TEST.POST.DETACHED";
    private const string DetachedAfterFailure = "TEST.POST.DETACHED.FAILS";
    private const string Critical = "TEST.POST.CRITICAL";
    private const string CriticalAfterFailure = "TEST.POST.CRITICAL.FAILS";
    private const int ExecutorRefusal = 62903;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly EndToEndTestKit _kit = new(fixture);
    private readonly PostProcessingScript _script = new();

    public static TheoryData<string, int?> Scopes => new()
    {
        { Detached, null },
        { DetachedAfterFailure, ExecutorRefusal },
    };

    public static TheoryData<PostBehavior, string> DetachedFailures => new()
    {
        { PostBehavior.Refuses, "n-06a" },
        { PostBehavior.Throws, "n-06b" },
        { PostBehavior.Confirms, "n-06c" },
        { PostBehavior.TimesOut, "n-06d" },
    };

    [Fact]
    public async Task Detached_ReturnsBeforeTheSignal_AndTheResultDoesNotChange()
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);
        _script.Signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var result = await NoteAsync(engine, "olá", "n-04", Detached);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.False(_script.Done.Task.IsCompleted);
        _script.Signal.SetResult();
        var run = await _script.Done.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);
        Assert.Equal(result.TransactionSeqLogId, run.Outcome.TransactionSeqLogId);
        Assert.True(result.IsSuccess);
    }

    [Theory]
    [MemberData(nameof(Scopes))]
    public async Task Detached_HasItsOwnScope_ThatOutlivesTheSession(string code, int? outcomeError)
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);
        _script.Signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await NoteAsync(engine, "olá", $"n-05-{code}", code);
        _script.Signal.SetResult();
        var run = await _script.Done.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);

        Assert.Null(run.ScopeFailure);
        Assert.NotNull(run.Marker);
        Assert.NotNull(_script.SessionMarker);
        Assert.NotSame(_script.SessionMarker, run.Marker);
        Assert.Equal(outcomeError, run.Outcome.IsSuccess ? null : run.Outcome.Errors[0].Code);
    }

    [Theory]
    [MemberData(nameof(DetachedFailures))]
    public async Task DetachedFailure_StaysInTheSpan_AndChangesNothing(PostBehavior behavior, string key)
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);
        using var spans = new SpanCapture();
        using var test = new Activity("test-06").Start();
        _script.Behavior = behavior;

        var result = await NoteAsync(engine, "olá", key, Detached);
        var callsAtTheResponse = _kit.Calls.Spt.Count;
        var run = await _script.Done.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.True(await EventuallyAsync(() => spans.Stopped.Any(span =>
            span.TraceId == test.TraceId && span.OperationName == "step.50" && span.Status == ActivityStatusCode.Error)));
        Assert.Equal("2,", await KeyStateAsync(database, key));
        Assert.Equal("C,-", await LogStateAsync(database, result.TransactionSeqLogId));
        if (behavior == PostBehavior.Confirms)
        {
            Assert.Equal(BksErrorCodes.PendingDecisionNotAllowed, Assert.Single(run.Decision!.Errors).Code);
            Assert.Equal(callsAtTheResponse, _kit.Calls.Spt.Count);
        }
    }

    [Fact]
    public async Task Critical_RunsBeforeTheResponse_WithTheOutcomeAndItsId()
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);

        var result = await NoteAsync(engine, "olá", "c-07a", Critical);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.True(_script.Done.Task.IsCompleted, "o crítico não terminou antes da resposta");
        var run = await _script.Done.Task;
        Assert.True(run.Outcome.IsSuccess);
        Assert.NotNull(run.Outcome.TransactionSeqLogId);
        Assert.Equal(result.TransactionSeqLogId, run.Outcome.TransactionSeqLogId);
    }

    [Fact]
    public async Task CriticalFailure_AfterAFailedExecutor_FollowsTheExecutorErrors_WithoutUndoing()
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);
        _script.Behavior = PostBehavior.Refuses;

        var result = await NoteAsync(engine, "olá", "c-07b", CriticalAfterFailure);

        Assert.Equal([ExecutorRefusal, PostProcessingScript.RefusalCode], result.Errors.Select(error => error.Code));
        Assert.Single(_kit.Calls.Masks, mask => (mask & (int)BksAction.Cancel) != 0);
        Assert.DoesNotContain(result.Errors, error => error.Code == BksErrorCodes.CriticalPostProcessingFailed);
    }

    [Fact]
    public async Task CriticalSuccess_InThePendingMode_WithoutDeciding_LeavesThePendingAwaiting()
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);

        var result = await PendingModeTests.PendingAsync(engine, "olá", "p-b1", Critical);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal(1, _script.Runs);
        Assert.Equal("P,-", await LogStateAsync(database, result.TransactionSeqLogId));
        Assert.Equal("4,", await KeyStateAsync(database, "p-b1"));
    }

    [Fact]
    public async Task ReplayOfTheKey_DoesNotRunTheCritical()
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);

        var first = await NoteAsync(engine, "olá", "c-b2", Critical);
        var replay = await NoteAsync(engine, "olá", "c-b2", Critical);

        Assert.True(first.IsSuccess, Errors(first));
        Assert.True(replay.IsSuccess, Errors(replay));
        Assert.Equal(first.TransactionSeqLogId, replay.TransactionSeqLogId);
        Assert.Equal(1, _script.Runs);
    }

    [Fact]
    public async Task KeyInProgress_DoesNotRunTheCritical()
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);
        await WriteKeyAsync(database, "c-b3", 1, Critical);

        var result = await NoteAsync(engine, "olá", "c-b3", Critical);

        Assert.Contains(result.Errors, error => error.Code == BksErrorCodes.ExecutionInProgress);
        Assert.Equal(0, _script.Runs);
    }

    private async Task<NpgsqlConnection> DatabaseAsync()
    {
        var database = await _kit.CreateDatabaseAsync();
        foreach (var code in new[] { Detached, DetachedAfterFailure, Critical, CriticalAfterFailure })
        {
            await WriteCatalogAsync(database, code);
        }

        return database;
    }

    private ServiceProvider Engine(NpgsqlConnection database) =>
        _kit.Engine(database, configure: services =>
        {
            services.AddSingleton(_script).AddScoped<ScopeMarker>();
            Register<MarkingNote>(services, Detached, critical: false);
            Register<FailingAfterExecute>(services, DetachedAfterFailure, critical: false);
            Register<MarkingNote>(services, Critical, critical: true);
            Register<FailingAfterExecute>(services, CriticalAfterFailure, critical: true);
        });

    private static void Register<TExecutor>(IServiceCollection services, string code, bool critical)
        where TExecutor : BksExecutor<NoteEnvelope, Created> =>
        services.AddBksTransaction<NoteText, NoteEnvelope, Created>(code, note => note
            .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<TExecutor>()
            .PostProcessing<ScriptedPostProcessing<NoteEnvelope>>(critical));

    private static async Task<bool> EventuallyAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + Patience;
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        return condition();
    }

    private class MarkingNote(ScopeMarker marker, PostProcessingScript script) : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct)
        {
            script.SessionMarker = marker;
            return Task.FromResult(BksResult<Created>.Success(validation));
        }
    }

    private sealed class FailingAfterExecute(ScopeMarker marker, PostProcessingScript script) : MarkingNote(marker, script)
    {
        protected override async Task<BksResult<Created>> ExecuteAsync(NoteEnvelope envelope, BksSptCall<Created> persist, CancellationToken ct)
        {
            await persist(ct);
            return BksResult<Created>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, ExecutorRefusal, "recusa depois da spt"));
        }
    }
}
