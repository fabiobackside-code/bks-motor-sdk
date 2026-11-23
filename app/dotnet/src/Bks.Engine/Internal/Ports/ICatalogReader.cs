using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Ports;

/// <summary>Leitura da linha ativa do código no catálogo, por transação e sem cache.</summary>
internal interface ICatalogReader
{
    Task<BksResult<CatalogEntry>> ReadAsync(string transactionCode, CancellationToken ct);
}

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
