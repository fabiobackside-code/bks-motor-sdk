using System;

namespace Bks.Engine;

/// <summary>A resposta de uma transação gravada ou consultada.</summary>
public sealed record BksReply
{
    /// <summary>Cria a resposta vazia, para dublê e desserialização.</summary>
    public BksReply()
    {
    }

    internal BksReply(BksPayload output, long? authorizationCode, bool isReplay, BksTransactionStatus status = BksTransactionStatus.Succeeded) =>
        (Output, AuthorizationCode, IsReplay, Status) = (output, authorizationCode, isReplay, status);

    /// <summary>O JSON de saída. No reenvio, vem sem os campos sensíveis, que o log não guarda.</summary>
    public BksPayload Output { get; init; } = BksPayload.Parse("{}");

    /// <summary>O número de autorização; nulo na consulta.</summary>
    public long? AuthorizationCode { get; init; }

    /// <summary>Verdadeiro quando a resposta veio de uma chamada anterior com a mesma chave.</summary>
    public bool IsReplay { get; init; }

    /// <summary>Verdadeiro quando a transação foi gravada e só o pós-processamento falhou.</summary>
    public bool PostProcessingFailed { get; init; }

    /// <summary>O estado da transação agora.</summary>
    public BksTransactionStatus Status { get; init; }
}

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
public sealed record BksLogEntry
{
    /// <summary>Cria a linha vazia, para dublê e desserialização.</summary>
    public BksLogEntry()
    {
    }

    /// <summary>O número de autorização.</summary>
    public long AuthorizationCode { get; init; }

    /// <summary>O código da transação.</summary>
    public int TransactionCode { get; init; }

    /// <summary>A tag do catálogo na hora do registro.</summary>
    public string TransactionTag { get; init; } = string.Empty;

    /// <summary>A versão do catálogo que rodou.</summary>
    public int Version { get; init; }

    /// <summary>O estado gravado.</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>O canal de origem.</summary>
    public string Channel { get; init; } = string.Empty;

    /// <summary>Quem registrou a transação.</summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>A chave de idempotência.</summary>
    public string IdempotencyKey { get; init; } = string.Empty;

    /// <summary>O contexto do registro.</summary>
    public string Context { get; init; } = string.Empty;

    /// <summary>A entrada recebida.</summary>
    public string Input { get; init; } = string.Empty;

    /// <summary>A entrada completada pelo pré-processamento.</summary>
    public string? CompletedInput { get; init; }

    /// <summary>A saída.</summary>
    public string? Output { get; init; }

    /// <summary>A recusa gravada.</summary>
    public string? Error { get; init; }

    /// <summary>Quando foi registrada.</summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>Quando foi concluída.</summary>
    public DateTime? FinishedAt { get; init; }

    /// <summary>A decisão da preparada.</summary>
    public string? Decision { get; init; }

    /// <summary>Quem decidiu.</summary>
    public string? DecidedBy { get; init; }

    /// <summary>Quando decidiu.</summary>
    public DateTime? DecidedAt { get; init; }

    /// <summary>O contexto da decisão.</summary>
    public string? DecisionContext { get; init; }

    /// <summary>A entrada da decisão.</summary>
    public string? DecisionInput { get; init; }

    /// <summary>A saída da decisão.</summary>
    public string? DecisionOutput { get; init; }

    /// <summary>A original, no estorno.</summary>
    public long? ReversesAuthorizationCode { get; init; }
}

/// <summary>Uma preparada aberta, à espera de decisão.</summary>
public sealed record BksPreparedEntry
{
    /// <summary>Cria a preparada vazia, para dublê e desserialização.</summary>
    public BksPreparedEntry()
    {
    }

    /// <summary>O número de autorização.</summary>
    public long AuthorizationCode { get; init; }

    /// <summary>O código da transação.</summary>
    public int TransactionCode { get; init; }

    /// <summary>A tag do catálogo na hora do registro.</summary>
    public string TransactionTag { get; init; } = string.Empty;

    /// <summary>O canal de origem.</summary>
    public string Channel { get; init; } = string.Empty;

    /// <summary>A chave de idempotência.</summary>
    public string IdempotencyKey { get; init; } = string.Empty;

    /// <summary>Quem preparou.</summary>
    public string UserId { get; init; } = string.Empty;

    /// <summary>Quando foi preparada.</summary>
    public DateTime CreatedAt { get; init; }
}
