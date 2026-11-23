using System;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>As actions da transação, combinadas por bitmask na chamada à <c>spt</c>.</summary>
[Flags]
public enum BksAction
{
    /// <summary>Valida, só consultando.</summary>
    Validate = 1,

    /// <summary>Executa e deixa a transação pendente.</summary>
    Execute = 2,

    /// <summary>Confirma o que o <see cref="Execute"/> deixou pendente.</summary>
    Confirm = 4,

    /// <summary>Desfaz o que o <see cref="Execute"/> gravou.</summary>
    Cancel = 8,
}
