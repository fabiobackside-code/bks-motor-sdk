using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sql;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.DecisionTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class DecisionTests(PostgreSqlFixture fixture)
{
    private const int DecisionMask = (int)(BksAction.Confirm | BksAction.Cancel);

    private readonly EndToEndTestKit _kit = new(fixture);

    [Theory]
    [InlineData(Confirm)]
    [InlineData(Cancel)]
    public async Task DecisionOfACodeWithoutLog_Refuses40011_WithoutCallingTheSpt(string route)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await DecideAsync<ReadNote>(engine, route, new BksTransactionKey(1, Read), null);

        PipelineTestKit.AssertFailure(result, BksErrorType.Contract, BksErrorCodes.OperationRequiresLog);
        Assert.Empty(_kit.Calls.Spt);
    }

    [Fact]
    public async Task KeyLeftInProgress_TheSameSessionConfirms()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await PendingModeTests.RefuseTheAwaitingKeyAsync(database);
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-06b");
        Assert.Equal("1,", await KeyStateAsync(database, "p-06b"));

        var result = await DecideAsync(engine, Confirm, id, "p-06b");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal("C,-", await LogStateAsync(database, id));
    }

    [Fact]
    public async Task Confirm_ReturnsTheOutputAndTheNsu_AndConcludesLogAndKey()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-08");

        var result = await DecideAsync(engine, Confirm, id, "p-08");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal(new Created(id), result.Value);
        Assert.Equal(id, result.TransactionSeqLogId);
        Assert.Equal("C,-", await LogStateAsync(database, id));
        Assert.Equal(1L, await CountAsync(database, "bks.business_log",
            $"transaction_id = {id} AND info_confirm IS NOT NULL AND completed_at IS NOT NULL"));
        Assert.Equal("2,", await KeyStateAsync(database, "p-08"));
        Assert.Contains(_kit.Calls.Masks, mask => (mask & (int)BksAction.Confirm) != 0);
    }

    [Fact]
    public async Task Cancel_ReturnsTheOutputAndTheNsu_WithTheCause60705_AndTheReplayReturns60705()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-09");

        var result = await DecideAsync(engine, Cancel, id, "p-09");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal(new Created(id), result.Value);
        Assert.Equal(id, result.TransactionSeqLogId);
        Assert.Equal("P,R", await LogStateAsync(database, id));
        Assert.Equal("60705", await CancelCauseCodeAsync(database, id));
        Assert.Equal("3,60705", await KeyStateAsync(database, "p-09"));
        var calls = _kit.Calls.Spt.Count;

        var replay = await PendingAsync(engine, "olá", "p-09");

        Assert.Contains(replay.Errors, error => error.Type == BksErrorType.Business && error.Code == BksErrorCodes.CancelledByDecision);
        Assert.Equal(calls, _kit.Calls.Spt.Count);
    }

    [Theory]
    [InlineData("UserId", "u-2", Confirm)]
    [InlineData("DeviceId", "d-2", Cancel)]
    [InlineData("Channel", "web", Confirm)]
    [InlineData("IdempotencyKey", "p-10-outra", Confirm)]
    [InlineData("ApproverId", "a-2", Cancel)]
    public async Task AnotherHeader_Refuses60700_NamingTheField_WithoutTheValues(string field, string value, string route)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-10", ApprovedHeader);
        var before = await SnapshotAsync(database);
        _kit.Calls.Clear();
        var (header, key) = Changed(field, value);

        var result = await DecideAsync(engine, route, id, key, header: header);

        AssertHeaderMismatch(result, field, value);
        Assert.Empty(_kit.Calls.Spt);
        Assert.Equal(before, await SnapshotAsync(database));
    }

    [Fact]
    public async Task ExecutionWithoutApprover_DoesNotCompareTheApprover()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-10b");

        var result = await DecideAsync(engine, Confirm, id, "p-10b", header: ApprovedHeader with { ApproverId = "a-9" });

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal("C,-", await LogStateAsync(database, id));
    }

    [Fact]
    public async Task DecidedTransaction_IsNotReplayedToAnotherHeader()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-10c");
        Assert.True((await DecideAsync(engine, Confirm, id, "p-10c")).IsSuccess);

        var result = await DecideAsync(engine, Confirm, id, "p-10c", header: Bks.Engine.Tests.Sessions.SessionTestKit.ValidHeader with { UserId = "u-2" });

        AssertHeaderMismatch(result, "UserId", "u-2");
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("other-code")]
    [InlineData("other-tenant")]
    public async Task NoPendingTransaction_Refuses60701_WithoutSayingWhy(string request)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        using var other = _kit.Engine(database, tenantId: "other");
        var id = await PendingIdAsync(engine, "p-11");
        _kit.Calls.Clear();
        var (asked, code, decider) = request switch
        {
            "missing" => (999999L, Note, engine),
            "other-code" => (id, OtherCode, engine),
            _ => (id, Note, other),
        };

        var result = await DecideAsync(decider, Confirm, asked, "p-11", code);

        var error = Assert.Single(result.Errors, item => item.Code == BksErrorCodes.NoPendingTransaction);
        Assert.Equal(BksErrorType.Business, error.Type);
        Assert.Equal($"não há transação {asked} pendente a decidir", error.Message);
        Assert.Empty(_kit.Calls.Spt);
    }

    [Theory]
    [InlineData(Confirm)]
    [InlineData(Cancel)]
    public async Task RepeatedDecision_ReplaysTheFirst_WithoutCallingTheSptNorWriting(string route)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-12");
        var first = await DecideAsync(engine, route, id, "p-12");
        Assert.True(first.IsSuccess, Errors(first));
        var before = await SnapshotAsync(database);
        _kit.Calls.Clear();

        var replay = await DecideAsync(engine, route, id, "p-12");

        Assert.True(replay.IsSuccess, Errors(replay));
        Assert.Equal(first.Value, replay.Value);
        Assert.Equal(first.TransactionSeqLogId, replay.TransactionSeqLogId);
        Assert.Empty(_kit.Calls.Spt);
        Assert.Equal(before, await SnapshotAsync(database));
    }

    [Fact]
    public async Task CancelOfACompensatedExecution_ReplaysTheRecordedOutput_Or60999WithoutAny()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var compensated = await NoteAsync(engine, "olá", "p-12b", ThrowsAfterExecute);
        var id = Assert.IsType<long>(compensated.TransactionSeqLogId);
        Assert.Equal("P,R", await LogStateAsync(database, id));

        var replay = await DecideAsync(engine, Cancel, id, "p-12b", ThrowsAfterExecute);

        Assert.True(replay.IsSuccess, Errors(replay));
        Assert.Equal(new Created(id), replay.Value);

        await SqlTestKit.ExecuteAsync(database, $"""
            UPDATE bks.business_log SET info_execute = info_execute - 'output', info_cancel = info_cancel - 'output'
             WHERE transaction_id = {id}
            """);

        var withoutOutput = await DecideAsync(engine, Cancel, id, "p-12b", ThrowsAfterExecute);

        Assert.Contains(withoutOutput.Errors, error => error.Code == 60999);
    }

    [Fact]
    public async Task ReplayOfTheCancelDecision_WithoutAnyOutput_IsTheSameSuccess()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var pending = await PendingAsync(engine, "olá", "p-r10");
        var id = Assert.IsType<long>(pending.TransactionSeqLogId);
        var first = await DecideAsync(engine, Cancel, id, "p-r10");
        Assert.True(first.IsSuccess, Errors(first));
        await SqlTestKit.ExecuteAsync(database, $"""
            UPDATE bks.business_log SET info_execute = info_execute - 'output', info_cancel = info_cancel - 'output'
             WHERE transaction_id = {id}
            """);

        var replay = await DecideAsync(engine, Cancel, id, "p-r10");

        Assert.True(replay.IsSuccess, Errors(replay));
        Assert.Null(replay.Value);
        Assert.Equal(id, replay.TransactionSeqLogId);
    }

    [Theory]
    [InlineData("cancelled", Confirm, BksErrorCodes.ConfirmOfCancelledTransaction)]
    [InlineData("confirmed", Cancel, BksErrorCodes.NoPendingTransaction)]
    [InlineData("reversed", Confirm, BksErrorCodes.NoPendingTransaction)]
    [InlineData("reversed", Cancel, BksErrorCodes.CancelOfReversedTransaction)]
    public async Task AcceptanceTable_RefusesWhatIsNoLongerPending(string state, string route, int code)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-13");
        await DecideToAsync(engine, database, id, "p-13", state);
        _kit.Calls.Clear();

        var result = await DecideAsync(engine, route, id, "p-13");

        var error = Assert.Single(result.Errors, item => item.Code == code);
        Assert.Equal(BksErrorType.Business, error.Type);
        Assert.Empty(_kit.Calls.Spt);
        if (code == BksErrorCodes.CancelOfReversedTransaction)
        {
            Assert.Contains("77", error.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task SptRefusingTheConfirm_KeepsThePending_AndTheCancelStillWorks()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-14", ConfirmRefuses);

        var refused = await DecideAsync(engine, Confirm, id, "p-14", ConfirmRefuses);

        Assert.Contains(refused.Errors, error => error.Type == BksErrorType.Business && error.Code == 62904);
        Assert.Equal("P,-", await LogStateAsync(database, id));
        Assert.Equal("4,", await KeyStateAsync(database, "p-14"));

        var cancelled = await DecideAsync(engine, Cancel, id, "p-14", ConfirmRefuses);

        Assert.True(cancelled.IsSuccess, Errors(cancelled));
        Assert.StartsWith("3,", await KeyStateAsync(database, "p-14"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExceptionInTheConfirm_Returns50002_WithoutCompensating()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-15", ThrowsBeforeConfirm);
        _kit.Calls.Clear();

        var result = await DecideAsync(engine, Confirm, id, "p-15", ThrowsBeforeConfirm);

        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, BksErrorCodes.UnexpectedExecutionFailure);
        Assert.DoesNotContain(_kit.Calls.Masks, mask => (mask & (int)BksAction.Cancel) != 0);
        Assert.Equal("P,-", await LogStateAsync(database, id));
    }

    [Fact]
    public async Task CancellationInTheConfirm_IsRethrown_WithoutCompensating()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-15b", CancelsInConfirm);
        _kit.Calls.Clear();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            DecideAsync(engine, Confirm, id, "p-15b", CancelsInConfirm, ct: _kit.Decision.Cancellation.Token));

        Assert.DoesNotContain(_kit.Calls.Masks, mask => (mask & (int)BksAction.Cancel) != 0);
    }

    [Fact]
    public async Task SimultaneousConfirmAndCancel_RecordOneDecision()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-16");
        var arrived = 0;
        var both = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _kit.Calls.BeforeSpt = async call =>
        {
            if ((call.Action & DecisionMask) != 0 && Interlocked.Increment(ref arrived) == 2)
            {
                both.TrySetResult();
            }

            await both.Task.WaitAsync(TimeSpan.FromSeconds(10));
        };

        var results = await Task.WhenAll(
            DecideAsync(engine, Confirm, id, "p-16"),
            DecideAsync(engine, Cancel, id, "p-16"));

        Assert.Single(results, result => result.IsSuccess);
        var loser = Assert.Single(results, result => !result.IsSuccess);
        Assert.Contains(loser.Errors, error => error.Code == BksErrorCodes.NoPendingTransaction);
        Assert.Equal(0L, await BothDecisionsAsync(database));
    }

    [Fact]
    public async Task HundredRaces_EachPendingEndsWithOneDecision()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        for (var round = 0; round < 100; round++)
        {
            var id = await PendingIdAsync(engine, $"p-16b-{round}");
            await Task.WhenAll(
                DecideAsync(engine, Confirm, id, $"p-16b-{round}"),
                DecideAsync(engine, Cancel, id, $"p-16b-{round}"));
        }

        Assert.Equal(0L, await BothDecisionsAsync(database));
        Assert.Equal(0L, await CountAsync(database, "bks.business_log", "info_confirm IS NULL AND info_cancel IS NULL"));
    }

    [Fact]
    public async Task OrphanOfTheCompleteMode_IsDecidedAsPending()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        using var call = new CancellationTokenSource();
        _kit.CancelAfterExecute(call);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => NoteAsync(engine, "olá", "p-e1", ct: call.Token));
        _kit.Calls.AfterSpt = null;
        var id = await SqlTestKit.ScalarAsync<long>(database, "SELECT max(transaction_id) FROM bks.business_log");
        await SqlTestKit.ExecuteAsync(database, $"""
            UPDATE bks.business_log SET reversed_at = NULL, info_cancel = NULL WHERE transaction_id = {id};
            UPDATE bks.idempotency SET status = 1, error = NULL, raw_data = NULL WHERE idempotency_key = 'p-e1';
            """);
        Assert.Equal("P,-", await LogStateAsync(database, id));
        Assert.Equal("1,", await KeyStateAsync(database, "p-e1"));

        var result = await DecideAsync(engine, Confirm, id, "p-e1");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal("2,", await KeyStateAsync(database, "p-e1"));
    }

    [Fact]
    public async Task NullKey_OnAPendingWithoutIdempotency_IsAccepted()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, null, NoKey);

        var result = await DecideAsync(engine, Confirm, id, null, NoKey);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal("C,-", await LogStateAsync(database, id));
    }

    [Fact]
    public async Task NullKey_OnAPendingWithKey_Refuses60700()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-e3");

        var result = await DecideAsync(engine, Confirm, id, null);

        AssertHeaderMismatch(result, "IdempotencyKey", "p-e3");
    }

    [Fact]
    public async Task ExecuteAsyncWithTheKeyOfAConfirmedPending_ReplaysTheConfirmation()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-e4");
        var confirmed = await DecideAsync(engine, Confirm, id, "p-e4");
        Assert.True(confirmed.IsSuccess, Errors(confirmed));
        _kit.Calls.Clear();

        var replay = await NoteAsync(engine, "olá", "p-e4");

        Assert.True(replay.IsSuccess, Errors(replay));
        Assert.Equal(confirmed.Value, replay.Value);
        Assert.Equal(id, replay.TransactionSeqLogId);
        Assert.Empty(_kit.Calls.Spt);
    }

    [Fact]
    public async Task ConfirmWithAnotherOutputType_Refuses40003()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-e5");

        var result = await DecideAsync<ReadNote>(engine, Confirm, new BksTransactionKey(id, Note), "p-e5");

        PipelineTestKit.AssertFailure(result, BksErrorType.Contract, BksErrorCodes.TransactionTypesMismatch);
    }

    [Fact]
    public async Task PendingOfHoursAgo_IsStillDecided()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, "p-e6");
        await SqlTestKit.ExecuteAsync(database, $"""
            UPDATE bks.business_log SET created_at = created_at - interval '10 hours' WHERE transaction_id = {id};
            UPDATE bks.idempotency SET created_at = created_at - interval '10 hours' WHERE idempotency_key = 'p-e6';
            """);

        var result = await DecideAsync(engine, Confirm, id, "p-e6");

        Assert.True(result.IsSuccess, Errors(result));
    }

    private static async Task<long> PendingIdAsync(
        Microsoft.Extensions.DependencyInjection.ServiceProvider engine, string? key, string code = Note, BksRequestHeader? header = null)
    {
        var pending = await PendingAsync(engine, "olá", key, code, header);
        Assert.True(pending.IsSuccess, Errors(pending));
        return Assert.IsType<long>(pending.TransactionSeqLogId);
    }

    private static Task<long> PendingIdAsync(
        Microsoft.Extensions.DependencyInjection.ServiceProvider engine, string key, BksRequestHeader header) =>
        PendingIdAsync(engine, key, Note, header);

    private static (BksRequestHeader Header, string Key) Changed(string field, string value) => field switch
    {
        "UserId" => (ApprovedHeader with { UserId = value }, "p-10"),
        "DeviceId" => (ApprovedHeader with { DeviceId = value }, "p-10"),
        "Channel" => (ApprovedHeader with { Channel = value }, "p-10"),
        "ApproverId" => (ApprovedHeader with { ApproverId = value }, "p-10"),
        _ => (ApprovedHeader, value),
    };

    private static void AssertHeaderMismatch(BksResult<Created> result, string field, string value)
    {
        var error = Assert.Single(result.Errors, item => item.Code == BksErrorCodes.DecisionHeaderMismatch);
        Assert.Equal(BksErrorType.Business, error.Type);
        Assert.Contains(field, error.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(value, error.Message, StringComparison.Ordinal);
    }

    private static async Task DecideToAsync(
        Microsoft.Extensions.DependencyInjection.ServiceProvider engine, NpgsqlConnection database, long id, string key, string state)
    {
        var decided = await DecideAsync(engine, state == "cancelled" ? Cancel : Confirm, id, key);
        Assert.True(decided.IsSuccess, Errors(decided));
        if (state == "reversed")
        {
            await SqlTestKit.ExecuteAsync(database, $"""
                UPDATE bks.business_log SET reversed_at = now(), reversal_transaction_id = 77 WHERE transaction_id = {id}
                """);
        }
    }

    private static Task<long> BothDecisionsAsync(NpgsqlConnection database) =>
        CountAsync(database, "bks.business_log", "info_confirm IS NOT NULL AND info_cancel IS NOT NULL");
}
