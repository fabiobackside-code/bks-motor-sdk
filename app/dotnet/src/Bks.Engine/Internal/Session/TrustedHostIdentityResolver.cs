using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Session;

/// <summary>Porta de identidade padrão: aceita o usuário que o host já resolveu.</summary>
internal sealed class TrustedHostIdentityResolver(BksEngineOptions options) : IBksIdentityResolver
{
    public Task<BksResult<BksIdentity>> ResolveAsync(BksRequestHeader header, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(header.UserId))
        {
            return Task.FromResult(BksResult<BksIdentity>.Failure(SessionErrors.IdentityRefused()));
        }

        var identity = new BksIdentity
        {
            Subject = header.UserId,
            TenantId = options.TenantId,
            Channel = header.Channel,
            ApproverId = header.ApproverId,
        };
        return Task.FromResult(BksResult<BksIdentity>.Success(identity));
    }
}
