namespace Bks.Engine.Internal.Domain;

/// <summary>A linha ativa do catálogo: a <c>spt</c>, os contratos, o tempo limite e as três declarações.</summary>
internal sealed record CatalogEntry(
    string TransactionCode,
    int Version,
    string SptName,
    string InputSchema,
    string OutputSchema,
    int TimeoutSeconds,
    bool WritesLog,
    bool UsesIdempotency,
    bool RuleInSpt);
