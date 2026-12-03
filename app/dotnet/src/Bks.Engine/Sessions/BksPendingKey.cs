using System;

namespace Bks.Engine.Sessions;

/// <summary>A transação pendente a decidir: o número que a execução devolveu e o código dela.</summary>
public readonly record struct BksPendingKey
{
    /// <summary>Cria a identificação; recusa código vazio.</summary>
    public BksPendingKey(long transactionSeqLogId, string transactionCode)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(transactionCode);
        TransactionSeqLogId = transactionSeqLogId;
        TransactionCode = transactionCode;
    }

    /// <summary>O número da transação.</summary>
    public long TransactionSeqLogId { get; }

    /// <summary>O código da transação.</summary>
    public string TransactionCode { get; }
}
