namespace Bks.Engine.Extensibility;

/// <summary>O que identifica a chave na consulta ao cache.</summary>
public sealed record BksIdempotencyLookup
{
    internal BksIdempotencyLookup(string tenantId, string channel, string idempotencyKey, string transactionCode)
    {
        TenantId = tenantId;
        Channel = channel;
        IdempotencyKey = idempotencyKey;
        TransactionCode = transactionCode;
    }

    /// <summary>Tenant da composição.</summary>
    public string TenantId { get; }

    /// <summary>Canal da identidade; vazio quando a identidade não traz canal.</summary>
    public string Channel { get; }

    /// <summary>Chave de idempotência da chamada.</summary>
    public string IdempotencyKey { get; }

    /// <summary>Código da transação da chamada.</summary>
    public string TransactionCode { get; }
}
