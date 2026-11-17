using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Session;

/// <summary>Porta de segredo padrão: os segredos das options, em memória.</summary>
internal sealed class InMemorySecretProvider(BksEngineOptions options) : IBksSecretProvider
{
    internal const int SecretNotFound = 52001;

    public Task<BksResult<BksSecret>> GetSecretAsync(string name, CancellationToken ct) =>
        Task.FromResult(Find(name));

    public Task<BksResult<BksSecret>> GetConnectionStringAsync(CancellationToken ct) =>
        Task.FromResult(Find(options.ConnectionSecretName));

    private BksResult<BksSecret> Find(string name) =>
        options.Secrets.TryGetValue(name, out var value)
            ? BksResult<BksSecret>.Success(new BksSecret(value))
            : BksResult<BksSecret>.Failure(
                new BksError(BksErrorType.Infrastructure, BksErrorOrigin.Engine, SecretNotFound, $"Segredo '{name}' não encontrado."));
}
