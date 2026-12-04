using System;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>Uma chamada da trilha da chave que mudou o estado, sem payload nem resultado.</summary>
public sealed record BksTransactionStep
{
    internal BksTransactionStep()
    {
    }

    /// <summary>A action da chamada.</summary>
    public required BksAction Action { get; init; }

    /// <summary>O estado da chave depois da chamada, como o banco o grava.</summary>
    public required int KeyStatus { get; init; }

    /// <summary>O código do erro; nulo no sucesso.</summary>
    public int? Code { get; init; }

    /// <summary>A mensagem do erro; nula no sucesso.</summary>
    public string? Message { get; init; }

    /// <summary>Quando a chamada foi registrada.</summary>
    public required DateTimeOffset At { get; init; }
}
