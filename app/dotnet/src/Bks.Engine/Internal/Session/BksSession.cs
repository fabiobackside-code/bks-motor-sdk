using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Internal.Pipeline;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Internal.Session;

/// <summary>Sessão aberta: a identidade, a data, o cabeçalho, a conexão e o escopo da unidade de trabalho.</summary>
internal sealed class BksSession(SessionOpening opening) : IBksSession, IInFlightMark
{
    private int _disposed;
    private int _inFlight;

    public BksIdentity Identity { get; } = opening.Identity!;

    public Guid CorrelationId { get; } = Guid.CreateVersion7();

    public DateOnly? ReferenceDate { get; } = opening.ReferenceDate;

    internal BksSecret ConnectionString { get; } = opening.ConnectionString!;

    internal BksRequestHeader Header { get; } = opening.Header;

    internal SessionConnection Connection { get; } = opening.Scope.ServiceProvider.GetRequiredService<SessionConnectionSlot>()
        .Bind(new SessionConnection(opening.ConnectionString!, opening.Scope.ServiceProvider));

    /// <summary>O escopo da sessão, de onde saem as portas e o executor.</summary>
    internal IServiceProvider Services => opening.Scope.ServiceProvider;

    /// <summary>Toma a marca de chamada em curso; falso quando outra chamada já a tem.</summary>
    public bool TryEnter() => Interlocked.CompareExchange(ref _inFlight, 1, 0) == 0;

    /// <summary>Solta a marca de chamada em curso.</summary>
    public void Exit() => Interlocked.Exchange(ref _inFlight, 0);

    public Task<BksResult<TOut>> ExecuteAsync<TIn, TOut>(string code, TIn input, string? idempotencyKey, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(code);
        var services = opening.Scope.ServiceProvider;
        var execution = new CompleteExecution(
            services.GetRequiredService<BksEngineOptions>(),
            services.GetRequiredService<TransactionRegistry>(),
            services.GetRequiredService<MessageContract>(),
            new ExecutionPorts(
                services.GetRequiredService<IBksAuthorizer>(),
                services.GetRequiredService<ICatalogReader>(),
                new IdempotencyStep(services.GetRequiredService<IIdempotencyStore>(), CacheProbeOf(services)),
                services.GetRequiredService<ISptRunner>(),
                services.GetRequiredService),
            this);
        var request = new ExecutionRequest<TIn>(Identity, Header, CorrelationId, ReferenceDate, code, input, idempotencyKey);
        return execution.ExecuteAsync<TIn, TOut>(request, ct);
    }

    private static IdempotencyCacheProbe? CacheProbeOf(IServiceProvider services) =>
        services.GetService<IBksIdempotencyCache>() is { } cache
            ? new IdempotencyCacheProbe(cache, services.GetRequiredService<IdempotencyCacheRegistration>().Critical)
            : null;

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            await Connection.DisposeAsync().ConfigureAwait(false);
            await opening.Scope.DisposeAsync().ConfigureAwait(false);
        }
    }
}
