using System;

namespace Bks.Engine.Sessions;

/// <summary>Uma transação pelo número que a execução devolveu e pelo código dela.</summary>
public readonly record struct BksTransactionKey
{
    /// <summary>Cria a identificação; recusa código vazio.</summary>
    public BksTransactionKey(long transactionSeqLogId, string transactionCode)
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
