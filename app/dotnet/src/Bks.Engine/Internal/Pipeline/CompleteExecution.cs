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

/// <summary>O núcleo do modo completo: registro, uso concorrente, autorização, catálogo, chave, contexto, contrato, <c>[20]</c> e <c>[40]</c>.</summary>
internal sealed class CompleteExecution(
    BksEngineOptions options,
    TransactionRegistry registry,
    MessageContract contract,
    ExecutionPorts ports,
    IInFlightMark mark)
{
    private const BksAction CompleteMask = BksAction.Validate | BksAction.Execute | BksAction.Confirm;

    private const int TimeoutCode = 50104;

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

        if (registration is not ITransactionBinding<TIn, TOut> binding
            || registration.InputType != typeof(TIn) || registration.OutputType != typeof(TOut))
        {
            return BksResult<TOut>.Failure(TransactionErrors.TypesMismatch(request.Code));
        }

        if (!mark.TryEnter())
        {
            return BksResult<TOut>.Failure(TransactionErrors.ConcurrentUse());
        }

        try
        {
            return await EnterAsync(request, registration.ExecutorType, binding, ct);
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

    private async Task<BksResult<TOut>> EnterAsync<TIn, TOut>(
        ExecutionRequest<TIn> request, Type executorType, ITransactionBinding<TIn, TOut> binding, CancellationToken ct)
    {
        var authorized = await ports.Authorizer.AuthorizeAsync(request.Identity, request.Code, CompleteMask, ct);
        if (!authorized.IsSuccess || !authorized.Value)
        {
            TransactionTelemetry.TagRefusal(
                authorized.Error?.Message ?? string.Empty,
                [request.Identity.Subject, request.Identity.ApproverId, request.Header.DeviceId]);
            return BksResult<TOut>.Failure(TransactionErrors.NotAuthorized());
        }

        var row = await ports.Catalog.ReadAsync(request.Code, ct);
        if (!row.IsSuccess)
        {
            return BksResult<TOut>.Failure(row.Errors);
        }

        if (row.Value!.UsesIdempotency && string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            return BksResult<TOut>.Failure(TransactionErrors.KeyRequired(request.Code));
        }

        var context = ContextOf(request, row.Value);
        var envelope = binding.CreateEnvelope(new BksEnvelopeSeed(context, request.Code), request.Input);
        var input = envelope.ToInputMessage();
        var violations = contract.Check(row.Value, input);
        if (violations.Count > 0)
        {
            return BksResult<TOut>.Failure(violations);
        }

        if (row.Value.UsesIdempotency)
        {
            var claimed = await ClaimKeyAsync(context, ct);
            if (!claimed.IsSuccess)
            {
                return BksResult<TOut>.Failure(claimed.Errors);
            }
        }

        return await RunExecutorAsync(context, row.Value, executorType, binding, envelope, input, ct);
    }

    private async Task<BksResult<bool>> ClaimKeyAsync(BksTransactionContext context, CancellationToken ct)
    {
        var outcome = await ports.Keys.ReadOutcomeAsync(context, ct);
        if (!outcome.IsSuccess)
        {
            return BksResult<bool>.Failure(outcome.Errors);
        }

        if (outcome.Value != 0)
        {
            return BksResult<bool>.Failure(TransactionErrors.KeyAlreadyUsed(context.TransactionCode));
        }

        var rows = await ports.Keys.RequestAsync(context, ct);
        if (!rows.IsSuccess)
        {
            return BksResult<bool>.Failure(rows.Errors);
        }

        return rows.Value == 0
            ? BksResult<bool>.Failure(TransactionErrors.KeyAlreadyUsed(context.TransactionCode))
            : BksResult<bool>.Success(true);
    }

    private async Task<BksResult<TOut>> RunExecutorAsync<TIn, TOut>(
        BksTransactionContext context,
        CatalogEntry row,
        Type executorType,
        ITransactionBinding<TIn, TOut> binding,
        BksTransactionEnvelope<TOut> envelope,
        BksActionMessage input,
        CancellationToken ct)
    {
        var gateway = new ActionGateway(context, row, ports.Runner);
        var result = await binding.RunAsync(ports.ExecutorOf(executorType), envelope, input, gateway, ct);
        if (!result.IsSuccess && row.UsesIdempotency && gateway.ExecutedTransactionId is null && !IsTimeout(result))
        {
            await ports.Keys.FailAsync(context, result.Errors[0], ct);
        }

        return row.WritesLog && gateway.ExecutedTransactionId is { } id ? result with { TransactionId = id } : result;
    }

    // Tempo esgotado deixa o desfecho em aberto: a chave fica em 1 para a apuração.
    private static bool IsTimeout<TOut>(BksResult<TOut> result) => result.Errors[0].Code == TimeoutCode;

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
