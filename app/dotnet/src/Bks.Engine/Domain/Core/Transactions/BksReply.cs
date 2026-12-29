using System;

namespace Bks.Engine;

/// <summary>A resposta de uma transação gravada ou consultada.</summary>
/// <param name="Output">O JSON de saída. No reenvio, vem sem os campos sensíveis, que o log não guarda.</param>
/// <param name="AuthorizationCode">O número de autorização; nulo na consulta.</param> <param name="Status">O estado dela agora.</param>
/// <param name="IsReplay">Verdadeiro quando a resposta veio de uma chamada anterior com a mesma chave.</param>
/// <param name="PostProcessingFailed">Verdadeiro quando a transação foi gravada e só o pós-processamento falhou.</param>
public sealed record BksReply(
    BksPayload Output, long? AuthorizationCode, bool IsReplay, bool PostProcessingFailed = false, BksTransactionStatus Status = BksTransactionStatus.Succeeded);

/// <summary>O estado de uma transação gravada.</summary>
public enum BksTransactionStatus
{
    /// <summary>Concluída: a fase única, a consulta ou a preparada confirmada.</summary>
    Succeeded,

    /// <summary>Preparada, à espera de confirmação ou desfazimento.</summary>
    Prepared,

    /// <summary>Preparada e desfeita.</summary>
    Undone,
}

/// <summary>Uma linha do log, do tenant da sessão. Os JSON vêm como texto, sem os campos sensíveis.</summary>
public sealed record BksLogEntry(
    long AuthorizationCode, int TransactionCode, string TransactionTag, int Version, string Status, string Channel, string UserId, string IdempotencyKey,
    string Context, string Input, string? CompletedInput, string? Output, string? Error, DateTime CreatedAt, DateTime? FinishedAt,
    string? Decision, string? DecidedBy, DateTime? DecidedAt, string? DecisionContext, string? DecisionInput, string? DecisionOutput,
    long? ReversesAuthorizationCode);

/// <summary>Uma preparada aberta, à espera de decisão.</summary>
public sealed record BksPreparedEntry(
    long AuthorizationCode, int TransactionCode, string TransactionTag, string Channel, string IdempotencyKey, string UserId, DateTime CreatedAt);
