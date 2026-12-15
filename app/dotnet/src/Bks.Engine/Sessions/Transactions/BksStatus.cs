namespace Bks.Engine.Sessions.Transactions;

/// <summary>O estado da transação, apurado pelo motor.</summary>
public enum BksStatus
{
    /// <summary>A chave abriu e o <c>Execute</c> ainda não gravou.</summary>
    Pending = 1,

    /// <summary>A execução está em andamento, dentro do tempo limite.</summary>
    Executing = 2,

    /// <summary>O <c>Execute</c> gravou e a decisão não veio.</summary>
    Executed = 3,

    /// <summary>A transação foi confirmada.</summary>
    Confirmed = 4,

    /// <summary>A transação confirmada foi estornada.</summary>
    Reversed = 5,

    /// <summary>A transação foi cancelada, ou falhou antes de gravar.</summary>
    Cancelled = 6,

    /// <summary>A execução passou do tempo limite sem desfecho conhecido.</summary>
    ExecutionUnknown = 7,

    /// <summary>O <c>Cancel</c> falhou e a transação segue gravada.</summary>
    CompensationFailed = 8,
}
