using System.Globalization;
using System.Numerics;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Domain;

/// <summary>O ponto único que monta a máscara, os estados e o <c>p_context</c> de uma chamada à <c>spt</c>.</summary>
internal static class ActionMask
{
    private const int Register = 16;

    private const BksAction Transitioners = BksAction.Execute | BksAction.Confirm | BksAction.Cancel;

    /// <summary>A forma da chamada da action; duas transicionadoras na mesma máscara recusam com <c>40006</c>; o <c>Cancel</c> depois do <c>Confirm</c> vai de <c>Confirmed</c> a <c>Reversed</c>.</summary>
    public static BksResult<ActionShape> Compose(BksAction action, CatalogEntry row, long? reversalOf = null, BksAction settled = default)
    {
        if (BitOperations.PopCount((uint)(action & Transitioners)) > 1)
        {
            return BksResult<ActionShape>.Failure(
                new BksError(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.TwoTransitionsInMask, "A máscara tem duas actions transicionadoras."));
        }

        var transitions = (action & Transitioners) != 0;
        var mask = (int)action | (row.WritesLog && transitions ? Register : 0);
        var (expected, target) = settled.HasFlag(BksAction.Confirm) && (action & Transitioners) == BksAction.Cancel ? ("Confirmed", "Reversed") : StatesOf(action & Transitioners);
        return BksResult<ActionShape>.Success(new ActionShape(mask, expected, target, ContextOf(row.RuleInSpt, reversalOf)));
    }

    private static (string? Expected, string? Target) StatesOf(BksAction transition) => transition switch
    {
        BksAction.Execute => (null, "Executed"),
        BksAction.Confirm => ("Executed", "Confirmed"),
        BksAction.Cancel => ("Executed", "Cancelled"),
        _ => (null, null),
    };

    private static string ContextOf(bool ruleInSpt, long? reversalOf)
    {
        var rule = ruleInSpt ? "true" : "false";
        var original = reversalOf is { } id ? ",\"reversal_of\":" + id.ToString(CultureInfo.InvariantCulture) : string.Empty;
        return "{\"bks\":{\"rule_in_spt\":" + rule + "}" + original + "}";
    }
}

/// <summary>A máscara com o bit de log, os estados esperado e alvo e o <c>p_context</c> da chamada.</summary>
internal sealed record ActionShape(int Mask, string? ExpectedStatus, string? TargetStatus, string ContextJson);
