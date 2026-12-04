using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Extensibility;
using Bks.Engine.Internal.Session;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.DecisionTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.RecoveryTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class RecoveryTests(PostgreSqlFixture fixture)
{
    private const BksAction CompleteMask = BksAction.Validate | BksAction.Execute | BksAction.Confirm;

    private static readonly BksAllowedAction[] NoActions = [];

    private readonly EndToEndTestKit _kit = new(fixture);

    [Fact]
    public async Task PendingTransaction_IsExecuted_WithTheHeaderTheRecordAndTheTrail()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var pending = await PendingAsync(engine, "olá", "r-01");
        var id = Assert.IsType<long>(pending.TransactionSeqLogId);

        var state = Succeeded(await RecoverAsync(engine, id));

        Assert.Equal(id, state.TransactionSeqLogId);
        Assert.Equal(Note, state.TransactionCode);
        Assert.Equal(BksStatus.Executed, state.Status);
        Assert.Equal("u-1,dev-1,,wallet,r-01", HeaderOf(state));
        Assert.Equal(new NoteText("olá"), state.Recorded!.ReadInput<NoteText>());
        Assert.Equal(new Created(id), state.Recorded.ReadOutput<Created>());
        Assert.Equal(["2:1:", "2:4:"], state.Steps.Select(StepOf));
        Assert.Equal(await TrailAsync(database, "r-01"), state.Steps.Select(StepOf));
        Assert.Equal([BksAllowedAction.Confirm, BksAllowedAction.Cancel], state.AllowedActions);
    }

    [Theory]
    [InlineData("confirmed")]
    [InlineData("cancelled")]
    [InlineData("reversed")]
    [InlineData("reversed-by-hand")]
    public async Task LogLine_DecidesTheStatusTheReversalAndTheActions(string kind)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var (id, reversal) = await PrepareAsync(engine, database, kind);

        var state = Succeeded(await RecoverAsync(engine, id));

        var (status, actions) = kind switch
        {
            "confirmed" => (BksStatus.Confirmed, new[] { BksAllowedAction.Reverse }),
            "cancelled" => (BksStatus.Cancelled, NoActions),
            _ => (BksStatus.Reversed, NoActions),
        };
        Assert.Equal(status, state.Status);
        Assert.Equal(reversal, state.ReversalTransactionId);
        Assert.Equal(actions, state.AllowedActions);
    }

    [Fact]
    public async Task CancelThatFailed_AsTheLastStep_IsCompensationFailed()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var failed = await NoteAsync(engine, "olá", "r-03", CancelFails);
        var id = Assert.IsType<long>(failed.TransactionSeqLogId);
        Assert.Equal("P,-", await LogStateAsync(database, id));
        await AddFailedCancelStepAsync(database, "r-03", id);

        var state = Succeeded(await RecoverAsync(engine, id, CancelFails));

        Assert.Equal(BksStatus.CompensationFailed, state.Status);
        Assert.Empty(state.AllowedActions);
        Assert.Equal(BksAction.Cancel, state.Steps[^1].Action);
        Assert.Equal(BksErrorCodes.CompensationFailed, state.Steps[^1].Code);
    }

    [Theory]
    [InlineData(false, 30, BksStatus.Executing, false)]
    [InlineData(true, 30, BksStatus.ExecutionUnknown, true)]
    [InlineData(true, 0, BksStatus.Executing, false)]
    [InlineData(null, 30, BksStatus.Cancelled, false)]
    public async Task KeyWithoutLogLine_DecidesTheStatusByTheKeyAndTheTimeout(bool? aged, int timeout, BksStatus status, bool close)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await SqlTestKit.ExecuteAsync(database, $"UPDATE bks.transaction_catalog SET timeout_seconds = {timeout} WHERE transaction_code = '{Note}'");
        await OpenKeyAsync(database, "r-04");
        await (aged switch { null => FailKeyAsync(database, "r-04"), true => AgeAsync(database, "r-04"), _ => Task.CompletedTask });

        var state = Succeeded(await RecoverByKeyAsync(engine, Note, "r-04"));

        Assert.Null(state.TransactionSeqLogId);
        Assert.Null(state.Recorded);
        Assert.Equal(status, state.Status);
        Assert.Equal(close ? [BksAllowedAction.Close] : NoActions, state.AllowedActions);
        Assert.Equal("u-1,dev-1,,wallet,r-04", HeaderOf(state));
        Assert.NotNull(state.Steps);
    }

    [Fact]
    public async Task PendingRecoveredByTheKey_IsTheSameStateAsByTheNsu()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = Assert.IsType<long>((await PendingAsync(engine, "olá", "r-04b")).TransactionSeqLogId);

        var byId = Succeeded(await RecoverAsync(engine, id));
        var byKey = Succeeded(await RecoverByKeyAsync(engine, Note, "r-04b"));

        Assert.Equal(BksStatus.Executed, byKey.Status);
        Assert.Equal(id, byKey.TransactionSeqLogId);
        Assert.Equal(Shape(byId), Shape(byKey));
    }

    [Fact]
    public async Task LogLineWithoutKey_HasNoSteps_AndIsAppraisedByTheLogAlone()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = Assert.IsType<long>((await PendingAsync(engine, "olá", null, NoKey)).TransactionSeqLogId);

        var state = Succeeded(await RecoverAsync(engine, id, NoKey));

        Assert.Equal(BksStatus.Executed, state.Status);
        Assert.NotNull(state.Steps);
        Assert.Empty(state.Steps);
        Assert.Null(state.Header.IdempotencyKey);
        Assert.Equal("wallet", state.Header.Channel);
        Assert.Equal([BksAllowedAction.Confirm, BksAllowedAction.Cancel], state.AllowedActions);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("other-code")]
    [InlineData("other-tenant")]
    public async Task TransactionNotFound_Refuses60706_WithoutSayingWhy(string request)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        using var other = _kit.Engine(database, tenantId: "beta");
        var id = Assert.IsType<long>((await PendingAsync(engine, "olá", "r-06")).TransactionSeqLogId);
        _kit.Calls.Clear();
        var (asked, code, recoverer) = request switch
        {
            "missing" => (999999L, Note, engine),
            "other-code" => (id, OtherCode, engine),
            _ => (id, Note, other),
        };

        var result = await RecoverAsync(recoverer, asked, code);

        AssertNotFound(result, $"não há transação {asked} com esse código");
        Assert.Empty(_kit.Calls.Spt);
    }

    [Fact]
    public async Task KeyNotFound_Refuses60706_WithTheWordKey_NeverTheValue()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await RecoverByKeyAsync(engine, Note, "r-06-inexistente");

        AssertNotFound(result, "não há transação chave com esse código");
    }

    [Fact]
    public async Task SessionWithoutAuthorization_IsRefusedAsTheExecutionWouldRefuse()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        var authorizer = new RecordingAuthorizer("negado");
        using var engine = _kit.Engine(database, configure: services => services.AddSingleton<IBksAuthorizer>(authorizer));
        var execution = await NoteAsync(engine, "olá", "r-07");
        authorizer.Calls.Clear();

        var byId = await RecoverAsync(engine, 1);
        var byKey = await RecoverByKeyAsync(engine, Note, "r-07");

        Assert.False(execution.IsSuccess);
        Assert.Equal(execution.Errors.Select(error => (error.Type, error.Code)), byId.Errors.Select(error => (error.Type, error.Code)));
        Assert.Equal(execution.Errors.Select(error => (error.Type, error.Code)), byKey.Errors.Select(error => (error.Type, error.Code)));
        Assert.All(authorizer.Calls, call => Assert.Equal((Note, CompleteMask), (call.Code, call.Action)));
        Assert.Equal(2, authorizer.Calls.Count);
        Assert.Empty(_kit.Calls.Spt);
    }

    [Fact]
    public async Task CodeWithoutLog_Refuses40011_BeforeReading()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var byId = await RecoverAsync(engine, 1, NoLog);
        var byKey = await RecoverByKeyAsync(engine, NoLog, "r-07b");

        PipelineTestKit.AssertFailure(byId, BksErrorType.Contract, BksErrorCodes.OperationRequiresLog);
        PipelineTestKit.AssertFailure(byKey, BksErrorType.Contract, BksErrorCodes.OperationRequiresLog);
    }

    [Fact]
    public async Task Recovery_WritesNothing_AndNeverCallsTheSpt_NorLeaksTheRecord()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var pending = Assert.IsType<long>((await PendingAsync(engine, "texto-gravado-8", "r-08a")).TransactionSeqLogId);
        var confirmed = Assert.IsType<long>((await NoteAsync(engine, "texto-gravado-8", "r-08b")).TransactionSeqLogId);
        await OpenKeyAsync(database, "r-08c");
        await AgeAsync(database, "r-08c");
        var before = await SnapshotAsync(database);
        _kit.Calls.Clear();
        using var spans = new RecoverySpans();

        Succeeded(await RecoverAsync(engine, pending));
        Succeeded(await RecoverAsync(engine, confirmed));
        Succeeded(await RecoverByKeyAsync(engine, Note, "r-08a"));
        Succeeded(await RecoverByKeyAsync(engine, Note, "r-08c"));

        Assert.Equal(before, await SnapshotAsync(database));
        Assert.Empty(_kit.Calls.Spt);
        Assert.DoesNotContain(spans.Own, span => span.OperationName == BksDiagnostics.SptExecSpanName);
        Assert.NotEmpty(spans.Own);
        Assert.DoesNotContain(spans.Texts(), text =>
            text.Contains("texto-gravado-8", StringComparison.Ordinal) || text.Contains("transaction_id", StringComparison.Ordinal));
    }

    [Fact]
    public async Task KeyOfTheExecution_RecordsTheUserAndTheDeviceOfTheSession()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "r-09");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal("u-1/dev-1", await SqlTestKit.ScalarAsync<string>(database, """
            SELECT user_id || '/' || device_id FROM bks.idempotency WHERE idempotency_key = 'r-09'
            """));
    }

    [Fact]
    public async Task OrphanOfTheCompleteMode_IsExecuted_AndTheDecisionDecidesIt()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        using var call = new CancellationTokenSource();
        _kit.CancelAfterExecute(call);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => NoteAsync(engine, "olá", "r-e1", ct: call.Token));
        _kit.Calls.AfterSpt = null;
        var id = await SqlTestKit.ScalarAsync<long>(database, "SELECT max(transaction_id) FROM bks.business_log");
        await SqlTestKit.ExecuteAsync(database, $"""
            UPDATE bks.business_log SET reversed_at = NULL, info_cancel = NULL WHERE transaction_id = {id};
            UPDATE bks.idempotency SET status = 1, error = NULL, raw_data = NULL WHERE idempotency_key = 'r-e1';
            """);

        var state = Succeeded(await RecoverAsync(engine, id));

        Assert.Equal(BksStatus.Executed, state.Status);
        Assert.Equal([BksAllowedAction.Confirm, BksAllowedAction.Cancel], state.AllowedActions);
        var decided = await DecideAsync(engine, Confirm, id, "r-e1");
        Assert.True(decided.IsSuccess, Errors(decided));
    }

    [Fact]
    public async Task TheReversalItself_IsConfirmed_WithTheOriginalAndTheReverseAction()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteReversalCatalogAsync(database);
        using var engine = _kit.Engine(database, configure: RegisterReversal);
        var original = Assert.IsType<long>((await NoteAsync(engine, "olá", "r-e2")).TransactionSeqLogId);
        var reversal = await ReverseByHandAsync(database, original, Reversal);

        var state = Succeeded(await RecoverAsync(engine, reversal, Reversal));

        Assert.Equal(BksStatus.Confirmed, state.Status);
        Assert.Equal(original, state.ReversalOf);
        Assert.Equal([BksAllowedAction.Reverse], state.AllowedActions);
    }

    [Fact]
    public void Recovery_IsAnInternalTypeOfItsOwnInThePipeline()
    {
        var recovery = typeof(BksSession).Assembly.GetTypes().Where(type =>
            type.Namespace == "Bks.Engine.Internal.Pipeline" && !type.IsPublic && type.Name.StartsWith("Recovery", StringComparison.Ordinal));

        Assert.NotEmpty(recovery);
    }

    private static string HeaderOf(BksTransactionState state) =>
        $"{state.Header.UserId},{state.Header.DeviceId},{state.Header.ApproverId},{state.Header.Channel},{state.Header.IdempotencyKey}";

    private static void AssertNotFound(BksResult<BksTransactionState> result, string message)
    {
        var error = Assert.Single(result.Errors, item => item.Code == BksErrorCodes.TransactionNotFound);
        Assert.Equal(BksErrorType.Business, error.Type);
        Assert.Equal(message, error.Message);
    }

    private static async Task<(long Id, long? Reversal)> PrepareAsync(
        ServiceProvider engine, Npgsql.NpgsqlConnection database, string kind)
    {
        if (kind == "cancelled")
        {
            var pending = Assert.IsType<long>((await PendingAsync(engine, "olá", "r-02")).TransactionSeqLogId);
            var decided = await DecideAsync(engine, Cancel, pending, "r-02");
            Assert.True(decided.IsSuccess, Errors(decided));
            return (pending, null);
        }

        var id = Assert.IsType<long>((await NoteAsync(engine, "olá", "r-02")).TransactionSeqLogId);
        switch (kind)
        {
            case "reversed":
                return (id, await ReverseByHandAsync(database, id, Note));
            case "reversed-by-hand":
                await MarkReversedAsync(database, id);
                break;
        }

        return (id, null);
    }
}
