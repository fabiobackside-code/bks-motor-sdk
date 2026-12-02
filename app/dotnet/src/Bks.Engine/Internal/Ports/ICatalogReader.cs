using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Ports;

/// <summary>Leitura da linha ativa do código no catálogo, por transação e sem cache.</summary>
internal interface ICatalogReader
{
    Task<BksResult<CatalogEntry>> ReadAsync(string transactionCode, CancellationToken ct);
}
