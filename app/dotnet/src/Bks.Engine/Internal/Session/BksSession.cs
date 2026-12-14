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
using Bks.Engine.Sessions.Transactions;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Internal.Session;

/// <summary>Sessão aberta: a identidade, a data, o cabeçalho, a conexão e o escopo da unidade de trabalho.</summary>
internal sealed class BksSession(SessionOpening opening) : IBksSession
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

    public Task<BksResult<TOut>> ExecuteAsync<TIn, TOut>(string code, TIn input, string? idempotencyKey, CancellationToken ct) =>
        ExecutionOf().ExecuteAsync<TIn, TOut>(RequestOf(code, input, idempotencyKey, BksExecutionMode.Complete), ct);

    public Task<BksResult<TOut>> ExecutePendingAsync<TIn, TOut>(string code, TIn input, string? idempotencyKey, CancellationToken ct) =>
        ExecutionOf().ExecuteAsync<TIn, TOut>(RequestOf(code, input, idempotencyKey, BksExecutionMode.Pending), ct);

    public Task<BksResult<TOut>> ReverseAsync<TIn, TOut>(
        string code, BksTransactionKey original, TIn input, string? idempotencyKey, CancellationToken ct)
    {
        var request = RequestOf(code, input, idempotencyKey, BksExecutionMode.Reverse) with { Original = original };
        return ExecutionOf().ExecuteAsync<TIn, TOut>(request, ct);
    }

    public Task<BksResult<bool>> EvaluateAsync<TIn>(string code, TIn input, CancellationToken ct)
    {
        var request = RequestOf(code, input, null, BksExecutionMode.Evaluate);
        var execution = ExecutionOf();
        return execution.Registry.Find(code) is { } registration
            ? registration.EvaluateAsync(execution, request, ct)
            : execution.ExecuteAsync<TIn, bool>(request, ct);
    }

    public Task<BksResult<TOut>> ConfirmPendingAsync<TOut>(BksTransactionKey pending, string? idempotencyKey, CancellationToken ct) =>
        DecisionOf().DecideAsync<TOut>(DecisionRequestOf(pending, idempotencyKey, BksExecutionMode.ConfirmPending), ct);

    public Task<BksResult<TOut>> CancelPendingAsync<TOut>(BksTransactionKey pending, string? idempotencyKey, CancellationToken ct) =>
        DecisionOf().DecideAsync<TOut>(DecisionRequestOf(pending, idempotencyKey, BksExecutionMode.CancelPending), ct);

    public Task<BksResult<BksTransactionState>> RecoverAsync(BksTransactionKey transaction, CancellationToken ct) =>
        RecoveryOf().RecoverAsync(RequestOf(transaction.TransactionCode, transaction, null, BksExecutionMode.Complete), ct);

    public Task<BksResult<BksTransactionState>> RecoverByKeyAsync(string code, string idempotencyKey, CancellationToken ct) =>
        RecoveryOf().RecoverByKeyAsync(RequestOf(code, idempotencyKey, idempotencyKey, BksExecutionMode.Complete), ct);

    public Task<BksResult<BksTransactionState>> CloseUnknownAsync(string code, string idempotencyKey, CancellationToken ct) =>
        RecoveryOf().CloseUnknownAsync(RequestOf(code, idempotencyKey, idempotencyKey, BksExecutionMode.Complete), ct);

    private ExecutionRequest<BksTransactionKey> DecisionRequestOf(BksTransactionKey pending, string? idempotencyKey, BksExecutionMode mode) =>
        RequestOf(pending.TransactionCode, pending, idempotencyKey, mode) with { TransactionSeqLogId = pending.TransactionSeqLogId };

    private DecisionExecution DecisionOf() => new(ExecutionOf(), LogOf(opening.Scope.ServiceProvider));

    private RecoveryExecution RecoveryOf() => new(ExecutionOf(), LogOf(opening.Scope.ServiceProvider));

    private static TracedLogReader LogOf(IServiceProvider services) => new(services.GetRequiredService<ITransactionLogReader>());

    private ExecutionRequest<TIn> RequestOf<TIn>(string code, TIn input, string? idempotencyKey, BksExecutionMode mode)
    {
        ArgumentNullException.ThrowIfNull(code);
        return new ExecutionRequest<TIn>(Identity, Header, CorrelationId, ReferenceDate, code, input, idempotencyKey, mode);
    }

    private CompleteExecution ExecutionOf()
    {
        var services = opening.Scope.ServiceProvider;
        return new CompleteExecution(
            services.GetRequiredService<BksEngineOptions>(),
            services.GetRequiredService<TransactionRegistry>(),
            services.GetRequiredService<MessageContract>(),
            new ExecutionPorts(
                services.GetRequiredService<IBksAuthorizer>(),
                services.GetRequiredService<ICatalogReader>(),
                new IdempotencyStep(services.GetRequiredService<IIdempotencyStore>(), CacheProbeOf(services)),
                services.GetRequiredService<ISptRunner>(),
                services.GetRequiredService,
                LogOf(services),
                DetachedScopesOf(services.GetRequiredService<IServiceScopeFactory>())),
            this);
    }

    private static Func<DetachedScope> DetachedScopesOf(IServiceScopeFactory scopes) => () =>
    {
        var scope = scopes.CreateAsyncScope();
        return new DetachedScope(scope.ServiceProvider.GetRequiredService, scope);
    };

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
