using System;
using System.Collections.Generic;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>O estado apurado de uma transação: o log, a chave e a trilha lidos sem gravar.</summary>
public sealed record BksTransactionState
{
    internal BksTransactionState()
    {
    }

    /// <summary>O número da transação no log; nulo quando não há linha.</summary>
    public long? TransactionSeqLogId { get; init; }

    /// <summary>O código da transação.</summary>
    public required string TransactionCode { get; init; }

    /// <summary>O estado apurado.</summary>
    public required BksStatus Status { get; init; }

    /// <summary>O cabeçalho da execução.</summary>
    public required BksExecutionHeader Header { get; init; }

    /// <summary>Quando a transação foi criada.</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>Quando a transação foi concluída; nulo enquanto não foi.</summary>
    public DateTimeOffset? CompletedAt { get; init; }

    /// <summary>A data de referência da execução.</summary>
    public DateOnly? ReferenceDate { get; init; }

    /// <summary>O número do estorno, quando houve estorno por transação.</summary>
    public long? ReversalTransactionId { get; init; }

    /// <summary>O número da original, quando esta transação é um estorno.</summary>
    public long? ReversalOf { get; init; }

    /// <summary>O que o log gravou no <c>Execute</c>; nulo sem linha no log.</summary>
    public BksRecordedExecution? Recorded { get; init; }

    /// <summary>Os passos da trilha da chave, em ordem; vazia, nunca nula.</summary>
    public required IReadOnlyList<BksTransactionStep> Steps { get; init; }

    /// <summary>As actions que o estado permite; vazia, nunca nula.</summary>
    public required IReadOnlyList<BksAllowedAction> AllowedActions { get; init; }
}
