using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;

namespace Bks.Engine.Sample.Api;

/// <summary>A conexão de cada tenant vem da seção <c>Tenants</c> da configuração.</summary>
public sealed class ConfiguredTenants(IConfiguration configuration) : IBksTenantDirectory
{
    /// <inheritdoc />
    public Task<BksResult<BksTenant>> ResolveAsync(string tenantId, CancellationToken ct) => Task.FromResult(
        configuration[$"Tenants:{tenantId}"] is { Length: > 0 } connection
            ? BksResult<BksTenant>.Success(new(tenantId, new BksSecret(connection)))
            : BksResult<BksTenant>.Failure(new BksError(BksErrorKind.Access, "SAMPLE.TENANTUNKNOWN", "O tenant não está configurado.")));
}

/// <summary>Só para teste manual: aceita o usuário declarado no cabeçalho, sem conferir credencial.</summary>
public sealed class DeclaredIdentity : IBksIdentityResolver
{
    /// <inheritdoc />
    public Task<BksResult<BksIdentity>> ResolveAsync(BksSessionRequest request, CancellationToken ct) => Task.FromResult(
        string.IsNullOrWhiteSpace(request.UserId)
            ? BksResult<BksIdentity>.Failure(new BksError(BksErrorKind.Access, "SAMPLE.USERREQUIRED", "Informe o usuário no cabeçalho X-User."))
            : BksResult<BksIdentity>.Success(new(request.TenantId, request.UserId)));
}

/// <summary>Só para teste manual: libera todo código, salvo para o usuário <c>blocked</c>.</summary>
public sealed class AllowAll : IBksAuthorizer
{
    /// <inheritdoc />
    public Task<BksResult<bool>> AuthorizeAsync(BksIdentity identity, string transactionCode, CancellationToken ct) =>
        Task.FromResult(BksResult<bool>.Success(identity.UserId != "blocked"));
}
