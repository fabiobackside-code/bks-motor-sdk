namespace Bks.Engine.Domain.Core.Catalog;

internal enum TransactionMode
{
    SinglePhase,
    TwoPhase,
    Query,
}

/// <summary>Uma versão corrente do catálogo, com os layouts já lidos.</summary>
internal sealed record CatalogEntry(
    int Code, string Tag, int Version, TransactionMode Mode, string Contract, string? ProcedureName,
    Layout Input, Layout Output, bool RequiresCode, int TimeoutSeconds, int? Reverses = null)
{
    /// <summary>O único contrato que o motor chama. A linha de outro, deixada pela rc.4, é recusada.</summary>
    public const string TemplateContract = "BKS";
}
