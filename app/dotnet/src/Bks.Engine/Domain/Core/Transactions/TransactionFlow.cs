using System.Collections.Generic;

namespace Bks.Engine.Domain.Core.Transactions;

/// <summary>Uma chamada da máquina de estados: as ações que a procedure roda, o estado de partida e o de chegada.</summary>
internal sealed record TransactionFlow(BksPhase Phase, IReadOnlyList<string> Actions, string? FromStatus, string? ToStatus)
{
    public static readonly TransactionFlow Single = new(BksPhase.Single, ["Validate", "Prepare", "Confirm"], null, "Succeeded");

    public static readonly TransactionFlow Validate = new(BksPhase.Validate, ["Validate"], null, null);

    public static readonly TransactionFlow Prepare = new(BksPhase.Prepare, ["Validate", "Prepare"], null, "Prepared");

    public static readonly TransactionFlow Confirm = new(BksPhase.Confirm, ["Confirm"], "Prepared", "Succeeded");

    public static readonly TransactionFlow Undo = new(BksPhase.Undo, ["Undo"], "Prepared", "Undone");
}
