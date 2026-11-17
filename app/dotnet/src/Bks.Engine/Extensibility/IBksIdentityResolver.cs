using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Extensibility;

/// <summary>Porta de identidade: quem age na sessão.</summary>
public interface IBksIdentityResolver
{
    /// <summary>A identidade do cabeçalho, ou a recusa.</summary>
    Task<BksResult<BksIdentity>> ResolveAsync(BksRequestHeader header, CancellationToken ct);
}
