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
            ? BksResult<BksTenant>.Success(new() { TenantId = tenantId, ConnectionString = new BksSecret(connection), SensitiveKey = SensitiveKey(tenantId) })
            : BksResult<BksTenant>.Failure(new BksError(49001, "SAMPLE.TENANTUNKNOWN", BksErrorKind.System, "O tenant não está configurado.")));

    private BksSecret? SensitiveKey(string tenantId) =>
        configuration[$"SensitiveKeys:{tenantId}"] is { Length: > 0 } key ? new BksSecret(key) : null;
}

/// <summary>Só para teste manual: aceita o usuário declarado no cabeçalho, sem conferir credencial.</summary>
public sealed class DeclaredIdentity : IBksIdentityResolver
{
    /// <inheritdoc />
    public Task<BksResult<BksIdentity>> ResolveAsync(BksSessionRequest request, CancellationToken ct) => Task.FromResult(
        string.IsNullOrWhiteSpace(request.UserId)
            ? BksResult<BksIdentity>.Failure(new BksError(49002, "SAMPLE.USERREQUIRED", BksErrorKind.System, "Informe o usuário no cabeçalho X-User."))
            : BksResult<BksIdentity>.Success(new() { TenantId = request.TenantId, UserId = request.UserId }));
}

/// <summary>Só para teste manual: libera todo código, salvo para o usuário <c>blocked</c>.</summary>
public sealed class AllowAll : IBksAuthorizer
{
    /// <inheritdoc />
    public Task<BksResult<bool>> AuthorizeAsync(BksIdentity identity, int transactionCode, CancellationToken ct) =>
        Task.FromResult(BksResult<bool>.Success(identity.UserId != "blocked"));
}
