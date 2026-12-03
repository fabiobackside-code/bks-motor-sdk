using System;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Extensibility;

/// <summary>Desfecho final de uma chave no cache: concluída com sucesso ou com erro.</summary>
public sealed record BksIdempotencyEntry
{
    private BksIdempotencyEntry(long? transactionId, string? rawData, BksError? error)
    {
        TransactionSeqLogId = transactionId;
        RawData = rawData;
        Error = error;
    }

    /// <summary>Verdadeiro quando a chave concluiu com sucesso.</summary>
    public bool IsSuccess => Error is null;

    /// <summary>Identidade da transação, quando a chamada a obteve.</summary>
    public long? TransactionSeqLogId { get; }

    /// <summary>Texto JSON dos dados brutos do sucesso, o mesmo que a chave guarda.</summary>
    public string? RawData { get; }

    /// <summary>Erro gravado na conclusão com erro.</summary>
    public BksError? Error { get; }

    /// <summary>A chave concluída com sucesso.</summary>
    public static BksIdempotencyEntry Succeeded(long? transactionId, string rawData)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rawData);
        return new BksIdempotencyEntry(transactionId, rawData, null);
    }

    /// <summary>A chave concluída com erro.</summary>
    public static BksIdempotencyEntry Failed(long? transactionId, BksError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new BksIdempotencyEntry(transactionId, null, error);
    }
}
