using System.Text.Json.Nodes;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Xunit;

namespace Bks.Engine.Tests.Internal.Domain;

public sealed class ActionMaskTests
{
    [Fact]
    public void TwoTransitioners_Return40006()
    {
        var shape = ActionMask.Compose(BksAction.Execute | BksAction.Confirm, RowOf(writesLog: true, ruleInSpt: false));

        Assert.False(shape.IsSuccess);
        var error = Assert.Single(shape.Errors);
        Assert.Equal(BksErrorType.Contract, error.Type);
        Assert.Equal(40006, error.Code);
    }

    [Theory]
    [InlineData(BksAction.Validate, true, 1, null, null)]
    [InlineData(BksAction.Validate, false, 1, null, null)]
    [InlineData(BksAction.Execute, true, 18, null, "Executed")]
    [InlineData(BksAction.Execute, false, 2, null, "Executed")]
    [InlineData(BksAction.Confirm, true, 20, "Executed", "Confirmed")]
    [InlineData(BksAction.Confirm, false, 4, "Executed", "Confirmed")]
    [InlineData(BksAction.Cancel, true, 24, "Executed", "Cancelled")]
    [InlineData(BksAction.Cancel, false, 8, "Executed", "Cancelled")]
    public void EachAction_HasTheMaskAndTheStates(BksAction action, bool writesLog, int mask, string? expected, string? target)
    {
        var shape = ActionMask.Compose(action, RowOf(writesLog, ruleInSpt: false));

        Assert.True(shape.IsSuccess);
        Assert.Equal(mask, shape.Value!.Mask);
        Assert.Equal(expected, shape.Value.ExpectedStatus);
        Assert.Equal(target, shape.Value.TargetStatus);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Context_CarriesTheRuleMode(bool ruleInSpt)
    {
        var shape = ActionMask.Compose(BksAction.Execute, RowOf(writesLog: true, ruleInSpt));

        var expected = JsonNode.Parse($$$"""{"bks": {"rule_in_spt": {{{(ruleInSpt ? "true" : "false")}}}}}""");
        Assert.True(JsonNode.DeepEquals(expected, JsonNode.Parse(shape.Value!.ContextJson)));
    }

    private static CatalogEntry RowOf(bool writesLog, bool ruleInSpt) =>
        new("T-MASK", 1, "bks.spt_mask", "{}", "{}", 30, writesLog, UsesIdempotency: false, ruleInSpt);
}
