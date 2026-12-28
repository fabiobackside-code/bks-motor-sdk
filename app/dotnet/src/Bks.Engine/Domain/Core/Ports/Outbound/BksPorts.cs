using System.Threading;
using System.Threading.Tasks;

namespace Bks.Engine;

/// <summary>Porta de tenant: qual banco atende cada um.</summary>
public interface IBksTenantDirectory
{
    /// <summary>O tenant com a conexão do banco dele, ou a recusa.</summary>
    Task<BksResult<BksTenant>> ResolveAsync(string tenantId, CancellationToken ct);
}

/// <summary>Porta de identidade: quem age na sessão.</summary>
public interface IBksIdentityResolver
{
    /// <summary>A identidade confirmada pela aplicação, com o tenant dela, ou a recusa.</summary>
    Task<BksResult<BksIdentity>> ResolveAsync(BksSessionRequest request, CancellationToken ct);
}

/// <summary>Porta de autorização: quem pode chamar cada código.</summary>
public interface IBksAuthorizer
{
    /// <summary>Sucesso com verdadeiro libera; qualquer outra resposta recusa.</summary>
    Task<BksResult<bool>> AuthorizeAsync(BksIdentity identity, string transactionCode, CancellationToken ct);
}
