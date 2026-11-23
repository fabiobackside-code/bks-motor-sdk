using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>O núcleo do modo completo: registro, uso concorrente, autorização, catálogo, chave e contexto.</summary>
internal sealed class CompleteExecution(
    BksEngineOptions options,
    TransactionRegistry registry,
    IBksAuthorizer authorizer,
    ICatalogReader catalog,
    IInFlightMark mark)
{
    private const BksAction CompleteMask = BksAction.Validate | BksAction.Execute | BksAction.Confirm;

    public async Task<BksResult<TOut>> ExecuteAsync<TIn, TOut>(ExecutionRequest<TIn> request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var activity = TransactionTelemetry.StartExecute(request.Code, request.Identity.Channel);
        var result = await GuardedAsync<TIn, TOut>(request, ct);
        if (!result.IsSuccess)
        {
            result = WithReportable(result);
            TransactionTelemetry.RecordFailure(activity, result.Errors);
        }

        return result;
    }

    private async Task<BksResult<TOut>> GuardedAsync<TIn, TOut>(ExecutionRequest<TIn> request, CancellationToken ct)
    {
        var registration = registry.Find(request.Code);
        if (registration is null)
        {
            return BksResult<TOut>.Failure(TransactionErrors.NotRegistered(request.Code));
        }

        if (registration.InputType != typeof(TIn) || registration.OutputType != typeof(TOut))
        {
            return BksResult<TOut>.Failure(TransactionErrors.TypesMismatch(request.Code));
        }

        if (!mark.TryEnter())
        {
            return BksResult<TOut>.Failure(TransactionErrors.ConcurrentUse());
        }

        try
        {
            return await EnterAsync<TIn, TOut>(request, ct);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            TransactionTelemetry.TagException(exception);
            return BksResult<TOut>.Failure(TransactionErrors.Unexpected());
        }
        finally
        {
            mark.Exit();
        }
    }

    private async Task<BksResult<TOut>> EnterAsync<TIn, TOut>(ExecutionRequest<TIn> request, CancellationToken ct)
    {
        var authorized = await authorizer.AuthorizeAsync(request.Identity, request.Code, CompleteMask, ct);
        if (!authorized.IsSuccess || !authorized.Value)
        {
            TransactionTelemetry.TagRefusal(
                authorized.Error?.Message ?? string.Empty,
                [request.Identity.Subject, request.Identity.ApproverId, request.Header.DeviceId]);
            return BksResult<TOut>.Failure(TransactionErrors.NotAuthorized());
        }

        var row = await catalog.ReadAsync(request.Code, ct);
        if (!row.IsSuccess)
        {
            return BksResult<TOut>.Failure(row.Errors);
        }

        if (row.Value!.UsesIdempotency && string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            return BksResult<TOut>.Failure(TransactionErrors.KeyRequired(request.Code));
        }

        return Continue<TOut>(ContextOf(request, row.Value));
    }

    // Ponto em que a fábrica do envelope continua o núcleo.
    private static BksResult<TOut> Continue<TOut>(BksTransactionContext context) =>
        BksResult<TOut>.Failure(TransactionErrors.Unexpected());

    private BksTransactionContext ContextOf<TIn>(ExecutionRequest<TIn> request, CatalogEntry row) => new()
    {
        TenantId = options.TenantId,
        UserId = request.Identity.Subject,
        Channel = request.Identity.Channel,
        ApproverId = request.Identity.ApproverId,
        DeviceId = request.Header.DeviceId,
        TransactionCode = request.Code,
        IdempotencyKey = row.UsesIdempotency ? request.IdempotencyKey : null,
        ReferenceDate = request.ReferenceDate,
        CorrelationId = request.CorrelationId,
        TraceId = Activity.Current?.TraceId.ToHexString(),
        SpanId = Activity.Current?.SpanId.ToHexString(),
        Mode = BksExecutionMode.Complete,
    };

    private BksResult<TOut> WithReportable<TOut>(BksResult<TOut> failure) =>
        failure.Errors.Any(error => error.Type == BksErrorType.Business)
            ? failure
            : BksResult<TOut>.Failure([.. failure.Errors, Reportable()]);

    private BksError Reportable() =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, options.DefaultFailureCode, options.DefaultFailureMessage);
}
