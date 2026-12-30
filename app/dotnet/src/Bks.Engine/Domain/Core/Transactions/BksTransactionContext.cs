using System;

namespace Bks.Engine;

/// <summary>A fase em que a transação roda.</summary>
public enum BksPhase
{
    /// <summary>A fase única: grava e conclui na mesma chamada.</summary>
    Single,

    /// <summary>A consulta, sem log.</summary>
    Query,

    /// <summary>A preparação de duas fases.</summary>
    Prepare,

    /// <summary>A confirmação da preparada.</summary>
    Confirm,

    /// <summary>O desfazimento da preparada.</summary>
    Undo,

    /// <summary>A validação sem gravar: não usa chave nem deixa log.</summary>
    Validate,
}

/// <summary>O contexto da transação, montado pelo motor a cada chamada e levado à procedure e às etapas.</summary>
public sealed record BksTransactionContext
{
    /// <summary>O tenant da sessão.</summary>
    public required string TenantId { get; init; }

    /// <summary>O usuário confirmado na abertura da sessão.</summary>
    public required string UserId { get; init; }

    /// <summary>O aprovador, quando a chamada tem alçada.</summary>
    public string? ApproverId { get; init; }

    /// <summary>O canal de origem.</summary>
    public required string Channel { get; init; }

    /// <summary>O dispositivo ou terminal de origem.</summary>
    public string? DeviceId { get; init; }

    /// <summary>A API ou o Worker que hospeda o motor.</summary>
    public required string SourceSystem { get; init; }

    /// <summary>O código da transação.</summary>
    public required int TransactionCode { get; init; }

    /// <summary>A tag do catálogo, só para leitura humana.</summary>
    public required string TransactionTag { get; init; }

    /// <summary>A versão do catálogo que roda.</summary>
    public required int Version { get; init; }

    /// <summary>A fase desta chamada.</summary>
    public required BksPhase Phase { get; init; }

    /// <summary>A chave de idempotência; nula na consulta.</summary>
    public string? IdempotencyKey { get; init; }

    /// <summary>O número de autorização (NSU) que o log deu à transação; nulo antes do registro e na consulta.</summary>
    public long? AuthorizationCode { get; init; }

    /// <summary>O número de autorização da original, no estorno.</summary>
    public long? ReversesAuthorizationCode { get; init; }

    /// <summary>A data de referência da sessão.</summary>
    public DateOnly? ReferenceDate { get; init; }

    /// <summary>A correlação ponta a ponta.</summary>
    public required Guid CorrelationId { get; init; }

    /// <summary>O trace do span corrente; nulo sem ouvinte.</summary>
    public string? TraceId { get; init; }

    /// <summary>O span corrente; nulo sem ouvinte.</summary>
    public string? SpanId { get; init; }

    /// <summary>O momento em que o motor montou o contexto.</summary>
    public required DateTimeOffset StartedAt { get; init; }

    /// <summary>O espaço do cliente, levado sem interpretação e fora do log.</summary>
    public BksPayload? Custom { get; init; }
}

/// <summary>Acha uma transação gravada pelo número de autorização, pela chave de idempotência ou pelos dois.</summary>
public sealed record BksTransactionLocator
{
    /// <summary>Pede pelo menos um dos dois. Com os dois, a transação precisa ter ambos.</summary>
    public BksTransactionLocator(long? authorizationCode, string? idempotencyKey)
    {
        if (authorizationCode is null && string.IsNullOrWhiteSpace(idempotencyKey))
        {
            throw new ArgumentException("Informe o número de autorização, a chave de idempotência ou os dois.");
        }

        (AuthorizationCode, IdempotencyKey) = (authorizationCode, string.IsNullOrWhiteSpace(idempotencyKey) ? null : idempotencyKey);
    }

    /// <summary>O número de autorização.</summary>
    public long? AuthorizationCode { get; }

    /// <summary>A chave de idempotência, no canal da sessão.</summary>
    public string? IdempotencyKey { get; }

    /// <summary>Pelo número de autorização.</summary>
    public static BksTransactionLocator ByCode(long authorizationCode) => new(authorizationCode, null);

    /// <summary>Pela chave de idempotência.</summary>
    public static BksTransactionLocator ByKey(string idempotencyKey) => new(null, idempotencyKey);
}
