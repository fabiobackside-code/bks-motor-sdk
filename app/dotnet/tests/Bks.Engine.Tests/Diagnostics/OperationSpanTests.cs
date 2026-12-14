using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Internal.Pipeline;
using Bks.Engine.Tests.Sessions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.DecisionTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.RecoveryTestKit;

namespace Bks.Engine.Tests.Diagnostics;

[Collection(PostgreSqlCollection.Name)]
public sealed class OperationSpanTests(PostgreSqlFixture fixture)
{
    private const string Critical = "TEST.SPAN.CRITICAL";
    private const string Detached = "TEST.SPAN.DETACHED";
    private const long Missing = 987_654_321;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private readonly EndToEndTestKit _kit = new(fixture);
    private readonly PostProcessingScript _script = new();

    public static TheoryData<string> Operations => new()
    {
        "execute", "execute_pending", "evaluate", "confirm", "cancel", "recover", "recover_by_key", "close", "reverse",
    };

    public static TheoryData<string> Readers => new() { "confirm", "cancel", "recover", "close", "reverse" };

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task Success_OpensOneSpanOfTheOperation_WithCodeChannelAndId(string operation)
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);
        var act = await PrepareAsync(database, engine, operation, refuse: false);
        using var spans = new RecoverySpans();

        var (errors, id) = await act();

        Assert.Empty(errors);
        var span = Assert.Single(spans.Own, item => item.OperationName == SpanOf(operation));
        Assert.Equal(CodeOf(operation), span.GetTagItem(BksDiagnostics.TransactionCodeTag));
        Assert.Equal("wallet", span.GetTagItem(BksDiagnostics.ChannelTag));
        Assert.Equal((object?)id, span.GetTagItem(BksDiagnostics.TransactionIdTag));
        Assert.NotEqual(ActivityStatusCode.Error, span.Status);
        if (operation == "evaluate")
        {
            Assert.DoesNotContain(spans.Own, item => item.OperationName == BksDiagnostics.IdempotencyCheckSpanName);
        }
    }

    [Theory]
    [MemberData(nameof(Operations))]
    public async Task Refusal_MarksTheSpanOfTheOperation_WithOneErrorEventPerError_AndNoId(string operation)
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);
        var act = await PrepareAsync(database, engine, operation, refuse: true);
        using var spans = new RecoverySpans();

        var (errors, _) = await act();

        Assert.NotEmpty(errors);
        var span = Assert.Single(spans.Own, item => item.OperationName == SpanOf(operation));
        Assert.Equal(ActivityStatusCode.Error, span.Status);
        Assert.Null(span.GetTagItem(BksDiagnostics.TransactionIdTag));
        var events = span.Events.Where(item => item.Name == BksDiagnostics.ErrorEventName).ToList();
        Assert.Equal(errors.Count, events.Count);
        Assert.All(events, item =>
        {
            var tags = item.Tags.Select(tag => tag.Key).ToList();
            Assert.Contains(BksDiagnostics.ErrorTypeTag, tags);
            Assert.Contains(BksDiagnostics.ErrorCodeTag, tags);
            Assert.Contains(BksDiagnostics.ErrorSourceTag, tags);
        });
    }

    [Theory]
    [MemberData(nameof(Readers))]
    public async Task LogRead_OpensTheReadSpan_UnderTheSpanOfTheOperation(string operation)
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);
        var act = await PrepareAsync(database, engine, operation, refuse: false);
        using var spans = new RecoverySpans();

        var (errors, _) = await act();

        Assert.Empty(errors);
        var own = spans.Own;
        var span = Assert.Single(own, item => item.OperationName == SpanOf(operation));
        Assert.Contains(own, item => item.OperationName == BksDiagnostics.TransactionReadSpanName && IsUnder(own, item, span));
        Assert.DoesNotContain(own, item => item.OperationName is "bks.pending.recover" or "bks.execution.record");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Steps_UseThePublicNames_AndStep50CarriesTheCriticality(bool critical)
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);
        using var spans = new RecoverySpans();

        var result = await NoteAsync(engine, "ok", $"st-{critical}", critical ? Critical : Detached);
        await _script.Done.Task.WaitAsync(Patience, TestContext.Current.CancellationToken);
        var step50 = await StoppedAsync(spans, BksDiagnostics.Step50SpanName);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal(("step.10", "step.40", "step.50"), (BksDiagnostics.Step10SpanName, BksDiagnostics.Step40SpanName, BksDiagnostics.Step50SpanName));
        var own = spans.Own;
        var execute = Assert.Single(own, item => item.OperationName == BksDiagnostics.TransactionExecuteSpanName);
        Assert.Contains(own, item => item.OperationName == BksDiagnostics.Step10SpanName && IsUnder(own, item, execute));
        Assert.Contains(own, item => item.OperationName == BksDiagnostics.Step40SpanName && IsUnder(own, item, execute));
        Assert.Equal(critical, step50.GetTagItem(BksDiagnostics.PostProcessingCriticalTag));
        Assert.Equal(execute.TraceId, step50.TraceId);
        if (!critical)
        {
            Assert.Equal(execute.SpanId, step50.ParentSpanId);
        }
    }

    [Theory]
    [InlineData(AutomaticReversalTests.Critical, PostBehavior.Refuses, "Success")]
    [InlineData(AutomaticReversalTests.CancelRefused, PostBehavior.Refuses, "Failure")]
    [InlineData(AutomaticReversalTests.Critical, PostBehavior.Succeeds, null)]
    public async Task AutomaticReversal_IsAnEventOfTheSpanOfTheOperation_WithTheOutcome(string code, PostBehavior behavior, string? outcome)
    {
        await using var database = await AutomaticReversalTests.DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        _script.Behavior = behavior;
        using var spans = new RecoverySpans();

        await NoteAsync(engine, "olá", $"ar-{code}-{behavior}", code);

        var execute = Assert.Single(spans.Own, item => item.OperationName == BksDiagnostics.TransactionExecuteSpanName);
        var reversals = execute.Events.Where(item => item.Name == BksDiagnostics.AutomaticReversalEventName).ToList();
        if (outcome is null)
        {
            Assert.Empty(reversals);
            return;
        }

        var reversal = Assert.Single(reversals);
        Assert.Equal(outcome, reversal.Tags.Single(tag => tag.Key == BksDiagnostics.OutcomeTag).Value);
    }

    private static string SpanOf(string operation) => operation switch
    {
        "execute" => BksDiagnostics.TransactionExecuteSpanName,
        "execute_pending" => BksDiagnostics.TransactionExecutePendingSpanName,
        "evaluate" => BksDiagnostics.TransactionEvaluateSpanName,
        "confirm" => BksDiagnostics.TransactionConfirmSpanName,
        "cancel" => BksDiagnostics.TransactionCancelSpanName,
        "recover" or "recover_by_key" => BksDiagnostics.TransactionRecoverSpanName,
        "close" => BksDiagnostics.TransactionCloseSpanName,
        _ => BksDiagnostics.TransactionReverseSpanName,
    };

    private static string CodeOf(string operation) =>
        operation == "reverse" ? ValidationStepTests.ValidatedReversal : ValidationStepTests.Validated;

    /// <summary>Prepara no banco o que a operação precisa e devolve a chamada dela, com os erros e o NSU do sucesso.</summary>
    internal static async Task<Func<Task<(IReadOnlyList<BksError> Errors, long? Id)>>> PrepareAsync(
        NpgsqlConnection database, ServiceProvider engine, string operation, bool refuse)
    {
        const string code = ValidationStepTests.Validated;
        var text = refuse ? "invalido" : "ok";
        var key = $"op-{operation}-{refuse}";
        switch (operation)
        {
            case "execute":
                return async () => Of(await NoteAsync(engine, text, key, code));
            case "execute_pending":
                return async () => Of(await PendingAsync(engine, text, key, code));
            case "evaluate":
                return async () => ((await EvaluateAsync(engine, code, text)).Errors, null);
            case "confirm":
            case "cancel":
                var pending = refuse ? Missing : await PendingIdAsync(engine, key);
                var route = operation == "confirm" ? Confirm : Cancel;
                return async () => Found(await DecideAsync(engine, route, pending, key, code), pending);
            case "recover":
                var recovered = refuse ? Missing : await ConfirmedIdAsync(engine, $"{key}-n");
                return async () => Found(await RecoverAsync(engine, recovered, code), recovered);
            case "recover_by_key":
                var keyed = refuse ? Missing : await ConfirmedIdAsync(engine, key);
                return async () => Found(await RecoverByKeyAsync(engine, code, refuse ? "nenhuma" : key), keyed);
            case "close":
                if (!refuse)
                {
                    await OpenKeyAsync(database, key, code);
                    await AgeAsync(database, key);
                }

                return async () => ((await CloseUnknownAsync(engine, code, refuse ? "nenhuma" : key)).Errors, null);
            default:
                var original = refuse ? Missing : await ConfirmedIdAsync(engine, $"{key}-o");
                return async () => Of(await ReverseAsync(engine, new BksTransactionKey(original, code), key));
        }
    }

    private static (IReadOnlyList<BksError>, long?) Of(BksResult<Created> result) =>
        (result.Errors, result.IsSuccess ? result.TransactionSeqLogId : null);

    private static (IReadOnlyList<BksError>, long?) Found<T>(BksResult<T> result, long id) =>
        (result.Errors, result.IsSuccess ? id : null);

    private static async Task<long> PendingIdAsync(ServiceProvider engine, string key)
    {
        var pending = await PendingAsync(engine, "ok", key, ValidationStepTests.Validated);
        Assert.True(pending.IsSuccess, Errors(pending));
        return pending.TransactionSeqLogId!.Value;
    }

    private static async Task<long> ConfirmedIdAsync(ServiceProvider engine, string key)
    {
        var confirmed = await NoteAsync(engine, "ok", key, ValidationStepTests.Validated);
        Assert.True(confirmed.IsSuccess, Errors(confirmed));
        return confirmed.TransactionSeqLogId!.Value;
    }

    private static async Task<BksResult<bool>> EvaluateAsync(ServiceProvider engine, string code, string text)
    {
        await using var session = await OpenAsync(engine);
        return await session.EvaluateAsync(code, new NoteText(text), TestContext.Current.CancellationToken);
    }

    private static async Task<BksResult<Created>> ReverseAsync(ServiceProvider engine, BksTransactionKey original, string key)
    {
        await using var session = await OpenAsync(engine);
        return await session.ReverseAsync<NoteText, Created>(
            ValidationStepTests.ValidatedReversal, original, new NoteText("estorno"), key, TestContext.Current.CancellationToken);
    }

    private static async Task<IBksSession> OpenAsync(ServiceProvider engine)
    {
        var opened = await SessionTestKit.OpenAsync(engine);
        Assert.True(opened.IsSuccess);
        return opened.Value!;
    }

    private static bool IsUnder(IReadOnlyList<Activity> own, Activity span, Activity ancestor)
    {
        for (var current = span; current is not null; current = own.FirstOrDefault(item => item.SpanId == current.ParentSpanId))
        {
            if (current.ParentSpanId == ancestor.SpanId)
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<Activity> StoppedAsync(RecoverySpans spans, string name)
    {
        var deadline = DateTime.UtcNow + Patience;
        while (DateTime.UtcNow < deadline)
        {
            if (spans.Own.FirstOrDefault(item => item.OperationName == name) is { } span)
            {
                return span;
            }

            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        return Assert.Single(spans.Own, item => item.OperationName == name);
    }

    private Task<NpgsqlConnection> DatabaseAsync() => DatabaseAsync(_kit);

    private ServiceProvider Engine(NpgsqlConnection database) => Engine(_kit, database, _script);

    /// <summary>Uma base com a nota validada, o estorno dela e as notas com pós crítico e não crítico.</summary>
    internal static async Task<NpgsqlConnection> DatabaseAsync(EndToEndTestKit kit)
    {
        var database = await ValidationStepTests.DatabaseAsync(kit);
        await WriteCatalogAsync(database, Critical);
        await WriteCatalogAsync(database, Detached);
        return database;
    }

    /// <summary>O motor com a nota validada, o estorno dela e as notas com pós, conduzidas pelo roteiro.</summary>
    internal static ServiceProvider Engine(EndToEndTestKit kit, NpgsqlConnection database, PostProcessingScript script) =>
        ValidationStepTests.Engine(kit, database, services =>
        {
            services.AddSingleton(script).AddScoped<ScopeMarker>();
            Register(services, Critical, critical: true);
            Register(services, Detached, critical: false);
        });

    private static void Register(IServiceCollection services, string code, bool critical) =>
        services.AddBksTransaction<NoteText, NoteEnvelope, Created>(code, note => note
            .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<ApprovingNote>()
            .Validation<TextValidation>().PostProcessing<ScriptedPostProcessing<NoteEnvelope>>(critical));
}
