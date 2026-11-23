using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Extensibility;

/// <summary>Porta de autorização, chamada antes da leitura do catálogo, sem tocar no banco.</summary>
public interface IBksAuthorizer
{
    /// <summary>Se a identidade pode pedir as actions da máscara no código; a recusa encerra a transação.</summary>
    Task<BksResult<bool>> AuthorizeAsync(BksIdentity identity, string transactionCode, BksAction action, CancellationToken ct);
}
