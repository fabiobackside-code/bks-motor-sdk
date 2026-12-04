using System;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>O contexto da transação, montado pelo motor; imutável e sem retorno da <c>spt</c>.</summary>
public sealed record BksTransactionContext
{
    /// <summary>Cria o contexto; o motor preenche cada campo antes da fábrica do envelope.</summary>
    public BksTransactionContext()
    {
    }

    /// <summary>O tenant das options.</summary>
    public required string TenantId { get; init; }

    /// <summary>O usuário da identidade da sessão.</summary>
    public required string UserId { get; init; }

    /// <summary>O canal da identidade da sessão.</summary>
    public string? Channel { get; init; }

    /// <summary>O aprovador da identidade da sessão, quando há.</summary>
    public string? ApproverId { get; init; }

    /// <summary>O dispositivo do cabeçalho da sessão.</summary>
    public required string DeviceId { get; init; }

    /// <summary>O código da transação pedido.</summary>
    public required string TransactionCode { get; init; }

    /// <summary>A chave de idempotência; nula no código sem idempotência.</summary>
    public string? IdempotencyKey { get; init; }

    /// <summary>A data de referência da sessão.</summary>
    public DateOnly? ReferenceDate { get; init; }

    /// <summary>A correlação da sessão.</summary>
    public required Guid CorrelationId { get; init; }

    /// <summary>O trace do span corrente; nulo sem ouvinte.</summary>
    public string? TraceId { get; init; }

    /// <summary>O span corrente; nulo sem ouvinte.</summary>
    public string? SpanId { get; init; }

    /// <summary>O modo em que a transação corre.</summary>
    public BksExecutionMode Mode { get; init; }

    /// <summary>O NSU que o log deu à transação; nulo na execução, o da pendente na decisão.</summary>
    public long? TransactionSeqLogId { get; init; }

    /// <summary>O número da transação original no estorno; nulo fora dele.</summary>
    public long? ReversalOf { get; init; }
}
