using System;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.AutomaticReversalTests;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class PostProcessingDecisionTests(PostgreSqlFixture fixture)
{
    private readonly EndToEndTestKit _kit = new(fixture);
    private readonly PostProcessingScript _script = new();

    public static TheoryData<string> OutOfPlace => new() { "completo", "executor em falha", "segunda chamada" };

    [Fact]
    public async Task CriticalFailure_OnTheLaterConfirm_UndoesTheConfirmed()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        var pending = await PendingModeTests.PendingAsync(engine, "olá", "d-11a", Critical);
        var id = pending.TransactionSeqLogId!.Value;
        _script.Behavior = PostBehavior.Refuses;

        var result = await DecisionTestKit.DecideAsync(engine, DecisionTestKit.Confirm, id, "d-11a", Critical);

        Assert.Equal([PostProcessingScript.RefusalCode, BksErrorCodes.CriticalPostProcessingFailed], result.Errors.Select(error => error.Code));
        Assert.Equal("C,R", await LogStateAsync(database, id));
        Assert.Equal(BksStatus.Reversed, RecoveryTestKit.Succeeded(await RecoveryTestKit.RecoverAsync(engine, id, Critical)).Status);
    }

    [Fact]
    public async Task FailedUndo_OnTheLaterConfirm_GoesToTheTrail_AndRecoveryReadsCompensationFailed()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        var pending = await PendingModeTests.PendingAsync(engine, "olá", "d-r05", AutomaticReversalTests.CancelRefused);
        var id = pending.TransactionSeqLogId!.Value;
        _script.Behavior = PostBehavior.Refuses;

        var result = await DecisionTestKit.DecideAsync(engine, DecisionTestKit.Confirm, id, "d-r05", AutomaticReversalTests.CancelRefused);

        Assert.Equal(BksErrorCodes.CompensationFailed, result.Errors[^1].Code);
        Assert.Contains(await RecoveryTestKit.TrailAsync(database, "d-r05"), step => step.StartsWith("8:", StringComparison.Ordinal) && step.EndsWith(":50204", StringComparison.Ordinal));
        var state = RecoveryTestKit.Succeeded(await RecoveryTestKit.RecoverAsync(engine, id, AutomaticReversalTests.CancelRefused));
        Assert.Equal(BksStatus.CompensationFailed, state.Status);
        Assert.DoesNotContain(BksAllowedAction.Reverse, state.AllowedActions);
    }

    [Fact]
    public async Task CriticalFailure_OnTheLaterCancel_FollowsTheCancel_WithoutUndoing()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        var pending = await PendingModeTests.PendingAsync(engine, "olá", "d-11b", Critical);
        var id = pending.TransactionSeqLogId!.Value;
        _script.Behavior = PostBehavior.Refuses;
        _kit.Calls.Clear();

        var result = await DecisionTestKit.DecideAsync(engine, DecisionTestKit.Cancel, id, "d-11b", Critical);

        Assert.Equal([BksErrorCodes.CancelledByDecision, PostProcessingScript.RefusalCode], result.Errors.Select(error => error.Code));
        var call = Assert.Single(_kit.Calls.Spt);
        Assert.NotEqual(0, call.Action & (int)BksAction.Cancel);
        Assert.Equal(BksStatus.Cancelled, RecoveryTestKit.Succeeded(await RecoveryTestKit.RecoverAsync(engine, id, Critical)).Status);
    }

    [Fact]
    public async Task TheCritical_ConfirmsThePending_InTheSameRequest()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        _script.Behavior = PostBehavior.Confirms;

        var result = await PendingModeTests.PendingAsync(engine, "olá", "p-16a", Critical);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal(result.TransactionSeqLogId, result.Value!.TransactionSeqLogId);
        Assert.Equal("2,", await KeyStateAsync(database, "p-16a"));
        Assert.Equal(BksStatus.Confirmed, RecoveryTestKit.Succeeded(await RecoveryTestKit.RecoverAsync(engine, result.TransactionSeqLogId!.Value, Critical)).Status);
    }

    [Fact]
    public async Task TheCritical_CancelsThePending_AndTheResponseIsTheCause_EvenIfItSucceeds()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        _script.Behavior = PostBehavior.Cancels;

        var result = await PendingModeTests.PendingAsync(engine, "olá", "p-16b", Critical);

        Assert.Equal([PostProcessingScript.CancelCause], result.Errors.Select(error => error.Code));
        Assert.Equal(BksStatus.Cancelled, RecoveryTestKit.Succeeded(await RecoveryTestKit.RecoverAsync(engine, result.TransactionSeqLogId!.Value, Critical)).Status);
    }

    [Theory]
    [MemberData(nameof(OutOfPlace))]
    public async Task TheDecision_OutOfPlace_Refuses40014_WithoutReachingTheSpt(string place)
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        _script.Behavior = place == "segunda chamada" ? PostBehavior.ConfirmsTwice : PostBehavior.ConfirmsQuietly;

        _ = place switch
        {
            "completo" => await NoteAsync(engine, "olá", "p-17a", Critical),
            "executor em falha" => await PendingModeTests.PendingAsync(engine, "olá", "p-17b", CriticalAfterFailure),
            _ => await PendingModeTests.PendingAsync(engine, "olá", "p-17c", Critical),
        };

        var run = await _script.Done.Task;
        Assert.Equal(BksErrorCodes.PendingDecisionNotAllowed, Assert.Single(run.Decision!.Errors).Code);
        var (confirms, cancels) = (Count(BksAction.Confirm), Count(BksAction.Cancel));
        Assert.Equal(place == "executor em falha" ? (0, 1) : (1, 0), (confirms, cancels));
    }

    [Fact]
    public async Task DecidingThenFailing_UndoesTheConfirmed()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        _script.Behavior = PostBehavior.ConfirmsThenRefuses;

        var result = await PendingModeTests.PendingAsync(engine, "olá", "p-18", Critical);

        Assert.Equal([PostProcessingScript.RefusalCode, BksErrorCodes.CriticalPostProcessingFailed], result.Errors.Select(error => error.Code));
        Assert.Contains(_kit.Calls.Spt, call => (call.Action & (int)BksAction.Cancel) != 0 && call.ExpectedStatus == "Confirmed");
        var state = RecoveryTestKit.Succeeded(await RecoveryTestKit.RecoverAsync(engine, result.TransactionSeqLogId!.Value, Critical));
        Assert.Equal(BksStatus.Reversed, state.Status);
        Assert.Null(state.ReversalTransactionId);
    }

    private int Count(BksAction action) => _kit.Calls.Masks.Count(mask => (mask & (int)action) != 0);
}
