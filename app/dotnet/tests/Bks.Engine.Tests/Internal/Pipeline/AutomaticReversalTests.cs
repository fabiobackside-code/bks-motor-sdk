using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sessions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class AutomaticReversalTests(PostgreSqlFixture fixture)
{
    public const string Critical = "TEST.AUTO.CRITICAL";
    public const string CriticalAfterFailure = "TEST.AUTO.FAILS";
    private const string CancelRefused = "TEST.AUTO.CANCELFAILS";
    private const string WithoutLog = "TEST.AUTO.NOLOG";
    private const string Reversal = "TEST.AUTO.REVERSAL";
    private const string UndoneMessage = "o pós-processamento crítico falhou e a transação foi desfeita";

    private readonly EndToEndTestKit _kit = new(fixture);
    private readonly PostProcessingScript _script = new();

    public static TheoryData<PostBehavior, int> CriticalFailures => new()
    {
        { PostBehavior.Refuses, PostProcessingScript.RefusalCode },
        { PostBehavior.Throws, BksErrorCodes.UnexpectedExecutionFailure },
        { PostBehavior.TimesOut, BksErrorCodes.UnexpectedExecutionFailure },
    };

    [Theory]
    [MemberData(nameof(CriticalFailures))]
    public async Task CriticalFailure_UndoesTheConfirmed_AndRecoveryReadsReversed(PostBehavior behavior, int postError)
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = Engine(_kit, database, _script);
        _script.Behavior = behavior;

        var result = await NoteAsync(engine, "olá", $"c-08-{behavior}", Critical);

        Assert.Equal([postError, BksErrorCodes.CriticalPostProcessingFailed], result.Errors.Take(2).Select(error => error.Code));
        var undone = result.Errors[1];
        Assert.Equal((BksErrorType.Infrastructure, BksErrorOrigin.Engine, UndoneMessage), (undone.Type, undone.Origin, undone.Message));
        var id = Assert.IsType<long>(result.TransactionSeqLogId);
        Assert.Equal("C,R", await LogStateAsync(database, id));
        Assert.Equal(1L, await CountAsync(database, "bks.business_log", $"transaction_id = {id} AND reversal_transaction_id IS NULL"));
        var state = RecoveryTestKit.Succeeded(await RecoveryTestKit.RecoverAsync(engine, id, Critical));
        Assert.Equal(BksStatus.Reversed, state.Status);
        Assert.Null(state.ReversalTransactionId);
        Assert.Empty(state.AllowedActions);
    }

    [Fact]
    public async Task ReplayOfTheUndoneKey_ReturnsTheSameFailure_WithoutSptNorPost()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = Engine(_kit, database, _script);
        _script.Behavior = PostBehavior.Refuses;
        var first = await NoteAsync(engine, "olá", "c-09", Critical);
        _kit.Calls.Clear();

        var replay = await NoteAsync(engine, "olá", "c-09", Critical);

        int[] both = [PostProcessingScript.RefusalCode, BksErrorCodes.CriticalPostProcessingFailed];
        Assert.Equal(both, first.Errors.Select(error => error.Code));
        Assert.Equal(both, replay.Errors.Select(error => error.Code));
        Assert.Equal(first.TransactionSeqLogId, replay.TransactionSeqLogId);
        Assert.Empty(_kit.Calls.Spt);
        Assert.Equal(1, _script.Runs);
        Assert.Equal("8:3:50205", (await RecoveryTestKit.TrailAsync(database, "c-09"))[^1]);
        Assert.Equal(1L, await CountAsync(database, "bks.business_log",
            $"transaction_id = {first.TransactionSeqLogId} AND info_cancel::text ~ '62902' AND info_cancel::text ~ '50205'"));
    }

    [Fact]
    public async Task TheUndo_ReachesTheSpt_WithConfirmedAndReversed_AndTheNoteIsGone()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = Engine(_kit, database, _script);
        _script.Behavior = PostBehavior.Refuses;

        var result = await NoteAsync(engine, "olá", "c-10", Critical);

        Assert.Contains(_kit.Calls.Spt, call =>
            (call.Action & (int)BksAction.Cancel) != 0 && call.ExpectedStatus == "Confirmed" && call.TargetStatus == "Reversed");
        Assert.Equal(0L, await CountAsync(database, "bks_sample.note", $"transaction_id = {result.TransactionSeqLogId}"));
    }

    [Fact]
    public async Task CriticalFailure_InThePendingMode_CancelsThePending()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = Engine(_kit, database, _script);
        _script.Behavior = PostBehavior.Refuses;

        var result = await PendingModeTests.PendingAsync(engine, "olá", "p-12", Critical);

        Assert.Equal([PostProcessingScript.RefusalCode, BksErrorCodes.CriticalPostProcessingFailed], result.Errors.Select(error => error.Code));
        Assert.Contains(_kit.Calls.Spt, call => (call.Action & (int)BksAction.Cancel) != 0 && call.ExpectedStatus == "Executed");
        Assert.Equal("P,R", await LogStateAsync(database, result.TransactionSeqLogId));
        var state = RecoveryTestKit.Succeeded(await RecoveryTestKit.RecoverAsync(engine, result.TransactionSeqLogId!.Value, Critical));
        Assert.Equal(BksStatus.Cancelled, state.Status);
    }

    [Fact]
    public async Task CriticalFailure_OnAReversal_UndoesIt_AndTheOriginalAcceptsANewReversal()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = Engine(_kit, database, _script);
        var original = await NoteAsync(engine, "olá", "o-13");
        var id = original.TransactionSeqLogId!.Value;
        _script.Behavior = PostBehavior.Refuses;

        var undone = await ReverseAsync(engine, id, "e-13a");

        Assert.Equal([PostProcessingScript.RefusalCode, BksErrorCodes.CriticalPostProcessingFailed], undone.Errors.Select(error => error.Code));
        Assert.Equal("C,R", await LogStateAsync(database, undone.TransactionSeqLogId));
        Assert.Equal("C,-", await LogStateAsync(database, id));
        var state = RecoveryTestKit.Succeeded(await RecoveryTestKit.RecoverAsync(engine, id));
        Assert.Equal(BksStatus.Confirmed, state.Status);
        Assert.Contains(BksAllowedAction.Reverse, state.AllowedActions);

        _script.Behavior = PostBehavior.Succeeds;
        var reversed = await ReverseAsync(engine, id, "e-13b");

        Assert.True(reversed.IsSuccess, Errors(reversed));
        Assert.Equal("C,R", await LogStateAsync(database, id));
        Assert.Equal(1L, await CountAsync(database, "bks.business_log", $"transaction_id = {id} AND reversal_transaction_id = {reversed.TransactionSeqLogId}"));
    }

    [Fact]
    public async Task FailedUndo_Adds50204_AndRecoveryReadsCompensationFailed()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = Engine(_kit, database, _script);
        _script.Behavior = PostBehavior.Refuses;

        var result = await NoteAsync(engine, "olá", "c-14", CancelRefused);

        Assert.Equal(
            [PostProcessingScript.RefusalCode, BksErrorCodes.CriticalPostProcessingFailed, BksErrorCodes.CompensationFailed],
            result.Errors.Select(error => error.Code));
        Assert.Contains(await RecoveryTestKit.TrailAsync(database, "c-14"), step => step.StartsWith("8:", StringComparison.Ordinal) && step.EndsWith(":50204", StringComparison.Ordinal));
        var state = RecoveryTestKit.Succeeded(await RecoveryTestKit.RecoverAsync(engine, result.TransactionSeqLogId!.Value, CancelRefused));
        Assert.Equal(BksStatus.CompensationFailed, state.Status);
    }

    [Fact]
    public async Task TokenCancelledDuringTheCritical_UndoesWithALiveToken_AndRethrows()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = Engine(_kit, database, _script);
        using var call = new CancellationTokenSource();
        _script.Behavior = PostBehavior.CancelsToken;
        _script.Cancellation = call;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => NoteAsync(engine, "olá", "c-b4", Critical, call.Token));

        Assert.Contains(_kit.Calls.Spt, spt => (spt.Action & (int)BksAction.Cancel) != 0 && spt.ExpectedStatus == "Confirmed");
        Assert.Equal(1L, await CountAsync(database, "bks.business_log", "idempotency_key = 'c-b4' AND status = 'C' AND reversed_at IS NOT NULL"));
    }

    [Fact]
    public async Task CriticalFailure_WithoutLog_UndoesWithoutTheRegisterBit()
    {
        var runner = new RecordingRunner();
        using var provider = ExecutorTestKit.Build(runner, PipelineTestKit.NoteRow(writesLog: false, usesIdempotency: false), configure: services =>
            services.AddBksTransaction<PipelineTestKit.NoteInput, PipelineTestKit.NoteEnvelope, PipelineTestKit.NoteOutput>(WithoutLog, note => note
                .Envelope((seed, input) => new PipelineTestKit.NoteEnvelope(seed, input)).Executor<PipelineTestKit.NoteExecutor>()
                .PostProcessing<RefusingNotePost>(critical: true)));
        var opened = await SessionTestKit.OpenAsync(provider);
        await using var session = opened.Value!;

        var result = await session.ExecuteAsync<PipelineTestKit.NoteInput, PipelineTestKit.NoteOutput>(
            WithoutLog, PipelineTestKit.Hello, null, TestContext.Current.CancellationToken);

        Assert.Equal([PostProcessingScript.RefusalCode, BksErrorCodes.CriticalPostProcessingFailed], result.Errors.Select(error => error.Code));
        Assert.Contains(runner.Calls, call => (call.Action & (int)BksAction.Cancel) != 0 && (call.Action & 16) == 0);
    }

    /// <summary>Uma base com os códigos de pós crítico no catálogo.</summary>
    internal static async Task<NpgsqlConnection> DatabaseAsync(EndToEndTestKit kit)
    {
        var database = await kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, Critical);
        await WriteCatalogAsync(database, CriticalAfterFailure);
        await WriteCatalogAsync(database, CancelRefused);
        await WriteCatalogAsync(database, Reversal, "bks_sample.spt_sample_note_reversal");
        return database;
    }

    /// <summary>O motor com os códigos de pós crítico, conduzidos pelo roteiro.</summary>
    internal static ServiceProvider Engine(EndToEndTestKit kit, NpgsqlConnection database, PostProcessingScript script) =>
        kit.Engine(database, configure: services =>
        {
            services.AddSingleton(script).AddScoped<ScopeMarker>();
            Register<ApprovingNote>(services, Critical);
            Register<FailingAfterExecute>(services, CriticalAfterFailure);
            Register<RefusingUndo>(services, CancelRefused);
            services.AddBksTransaction<NoteText, ReversalNoteEnvelope, Created>(Reversal, reversal => reversal
                .Envelope((seed, input) => new ReversalNoteEnvelope(seed, input)).Executor<ApprovingReversal>()
                .PostProcessing<ScriptedPostProcessing<ReversalNoteEnvelope>>(critical: true).Reverses(Note));
        });

    private static void Register<TExecutor>(IServiceCollection services, string code)
        where TExecutor : BksExecutor<NoteEnvelope, Created> =>
        services.AddBksTransaction<NoteText, NoteEnvelope, Created>(code, note => note
            .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<TExecutor>()
            .PostProcessing<ScriptedPostProcessing<NoteEnvelope>>(critical: true));

    private static async Task<BksResult<Created>> ReverseAsync(ServiceProvider engine, long original, string key)
    {
        var opened = await SessionTestKit.OpenAsync(engine);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        return await session.ReverseAsync<NoteText, Created>(
            Reversal, new BksTransactionKey(original, Note), new NoteText("estorno"), key, TestContext.Current.CancellationToken);
    }

    private sealed class RefusingUndo : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));

        protected override Task<BksResult<Created>> CancelAsync(NoteEnvelope envelope, BksError cause, BksSptCall<Created> persist, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, 62907, "o desfazer recusou")));
    }

    private sealed class RefusingNotePost : BksPostProcessingStep<PipelineTestKit.NoteEnvelope, PipelineTestKit.NoteOutput>
    {
        protected override Task<BksResult<bool>> ProcessAsync(
            PipelineTestKit.NoteEnvelope envelope, BksResult<PipelineTestKit.NoteOutput> outcome,
            BksPendingDecision<PipelineTestKit.NoteOutput> decision, CancellationToken ct) =>
            Task.FromResult(BksResult<bool>.Failure(
                new BksError(BksErrorType.Business, BksErrorOrigin.Application, PostProcessingScript.RefusalCode, "recusa do pós-processamento")));
    }

    private sealed class FailingAfterExecute : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));

        protected override async Task<BksResult<Created>> ExecuteAsync(NoteEnvelope envelope, BksSptCall<Created> persist, CancellationToken ct)
        {
            await persist(ct);
            return BksResult<Created>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, 62903, "recusa depois da spt"));
        }
    }
}
