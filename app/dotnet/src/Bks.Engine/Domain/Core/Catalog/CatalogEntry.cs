namespace Bks.Engine.Domain.Core.Catalog;

internal enum TransactionMode
{
    SinglePhase,
    TwoPhase,
    Query,
}

/// <summary>Uma versão corrente do catálogo, com os layouts já lidos.</summary>
internal sealed record CatalogEntry(
    string Code, int Version, TransactionMode Mode, string Contract, string? ProcedureName,
    Layout Input, Layout Output, bool RequiresCode, int TimeoutSeconds, string? Reverses = null);
