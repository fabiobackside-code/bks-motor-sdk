using System;

namespace Bks.Engine;

/// <summary>O pedido de abertura da sessão. O que ele traz entra no contexto de toda transação da sessão.</summary>
public sealed record BksSessionRequest
{
    /// <summary>O tenant em que a sessão roda.</summary>
    public required string TenantId { get; init; }

    /// <summary>O usuário declarado; quem o confirma é o <see cref="IBksIdentityResolver"/>.</summary>
    public required string UserId { get; init; }

    /// <summary>O canal de origem, como <c>app</c>.</summary>
    public required string Channel { get; init; }

    /// <summary>O aprovador, quando a chamada tem alçada.</summary>
    public string? ApproverId { get; init; }

    /// <summary>O dispositivo ou terminal de origem.</summary>
    public string? DeviceId { get; init; }

    /// <summary>A data de referência do negócio, como a data contábil.</summary>
    public DateOnly? ReferenceDate { get; init; }

    /// <summary>A correlação ponta a ponta; sem ela, o motor gera uma.</summary>
    public Guid? CorrelationId { get; init; }

    /// <summary>O espaço do cliente: vai no contexto sem interpretação e não entra no log.</summary>
    public BksPayload? Custom { get; init; }
}

/// <summary>A identidade confirmada.</summary>
public sealed record BksIdentity
{
    /// <summary>O tenant do usuário.</summary>
    public required string TenantId { get; init; }

    /// <summary>O usuário confirmado.</summary>
    public required string UserId { get; init; }
}

/// <summary>Um tenant, a conexão do banco dele e a chave do HMAC dos campos sensíveis, quando houver.</summary>
public sealed record BksTenant
{
    /// <summary>O identificador do tenant.</summary>
    public required string TenantId { get; init; }

    /// <summary>A conexão do banco do tenant.</summary>
    public required BksSecret ConnectionString { get; init; }

    /// <summary>A chave do HMAC dos campos sensíveis; nula quando o tenant não tem.</summary>
    public BksSecret? SensitiveKey { get; init; }
}
