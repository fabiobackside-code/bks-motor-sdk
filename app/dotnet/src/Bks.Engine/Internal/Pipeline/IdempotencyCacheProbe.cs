using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Extensibility;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>A consulta ao cache do consumidor na etapa da chave; a falha segue pelo banco ou recusa, conforme o registro.</summary>
internal sealed class IdempotencyCacheProbe(IBksIdempotencyCache cache, bool critical)
{
    /// <summary>Sucesso com a entrada achada ou com <c>null</c> para ir ao banco; falha só no cache crítico.</summary>
    public async Task<BksResult<BksIdempotencyEntry?>> FindAsync(BksTransactionContext context, Activity? activity, CancellationToken ct)
    {
        var lookup = new BksIdempotencyLookup(
            context.TenantId, context.Channel ?? string.Empty, context.IdempotencyKey ?? string.Empty, context.TransactionCode);
        BksResult<BksIdempotencyEntry?> found;
        try
        {
            found = await cache.FindAsync(lookup, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return Failed(activity, BksDiagnostics.ExceptionTypeTag, exception.GetType().FullName);
        }

        if (!found.IsSuccess)
        {
            return Failed(activity, BksDiagnostics.ErrorCodeTag, found.Errors.Count > 0 ? found.Errors[0].Code : null);
        }

        activity?.SetTag(BksDiagnostics.IdempotencyCacheOutcomeTag,
            found.Value is null ? BksDiagnostics.IdempotencyCacheMiss : BksDiagnostics.IdempotencyCacheHit);
        return BksResult<BksIdempotencyEntry?>.Success(found.Value);
    }

    private BksResult<BksIdempotencyEntry?> Failed(Activity? activity, string tag, object? value)
    {
        activity?.SetTag(BksDiagnostics.IdempotencyCacheOutcomeTag, BksDiagnostics.IdempotencyCacheFailed);
        EngineMetrics.CountCacheFailure();
        activity?.AddEvent(new ActivityEvent(BksDiagnostics.ErrorEventName, tags: new ActivityTagsCollection { [tag] = value }));
        return critical
            ? BksResult<BksIdempotencyEntry?>.Failure(TransactionErrors.CriticalCacheFailed())
            : BksResult<BksIdempotencyEntry?>.Success(null);
    }
}
