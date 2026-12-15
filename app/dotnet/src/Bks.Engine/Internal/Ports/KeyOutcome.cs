namespace Bks.Engine.Internal.Ports;

/// <summary>O desfecho da chave no banco, como a <c>bks.fcn_idempotency</c> o devolve.</summary>
internal sealed record KeyOutcome(int Outcome, string? TransactionCode, long? TransactionSeqLogId, string? RawData, string? Error)
{
    /// <summary>A chave ausente: segue.</summary>
    public static KeyOutcome Absent { get; } = new(0, null, null, null, null);
}
