using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Internal.Domain;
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

    public async Task<BksResult<TOut>> ExecuteAsync<TIn, TOut>(ExecutionRequest<TIn> request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var activity = TransactionTelemetry.StartExecute(request.Code, request.Identity.Channel);
        var admitted = Admit<TIn, TOut>(request);
        if (!admitted.IsSuccess)
        {
            return Report(activity, BksResult<TOut>.Failure(admitted.Errors));
        }

        try
        {
            var prepared = await PrepareAsync(request, admitted.Value!, ct).ConfigureAwait(false);
            var result = prepared.IsSuccess ? await RunExecutorAsync(prepared.Value!, ct).ConfigureAwait(false) : BksResult<TOut>.Failure(prepared.Errors);
            return Report(activity, result);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            TransactionTelemetry.TagException(exception);
            return Report(activity, BksResult<TOut>.Failure(TransactionErrors.Unexpected()));
        }
        finally
        {
            mark.Exit();
        }
    }

    private BksResult<Admission<TIn, TOut>> Admit<TIn, TOut>(ExecutionRequest<TIn> request)
    {
        var registration = registry.Find(request.Code);
        if (registration is null)
        {
            return BksResult<Admission<TIn, TOut>>.Failure(TransactionErrors.NotRegistered(request.Code));
        }

        if (registration is not ITransactionBinding<TIn, TOut> binding
            || registration.InputType != typeof(TIn) || registration.OutputType != typeof(TOut))
        {
            return BksResult<Admission<TIn, TOut>>.Failure(TransactionErrors.TypesMismatch(request.Code));
        }

        return mark.TryEnter()
            ? BksResult<Admission<TIn, TOut>>.Success(new Admission<TIn, TOut>(registration.ExecutorType, binding))
            : BksResult<Admission<TIn, TOut>>.Failure(TransactionErrors.ConcurrentUse());
    }

    private async Task<BksResult<Prepared<TIn, TOut>>> PrepareAsync<TIn, TOut>(
        ExecutionRequest<TIn> request, Admission<TIn, TOut> admission, CancellationToken ct)
    {
        var row = await AuthorizeAndReadCatalogAsync(request, ct).ConfigureAwait(false);
        if (!row.IsSuccess)
        {
            return BksResult<Prepared<TIn, TOut>>.Failure(row.Errors);
        }

        var context = ContextOf(request, row.Value!);
        var envelope = admission.Binding.CreateEnvelope(new BksEnvelopeSeed(context, request.Code), request.Input);
        var input = envelope.ToInputMessage();
        var violations = await contract.CheckAsync(row.Value!, input, ct).ConfigureAwait(false);
        if (violations.Count > 0)
        {
            return BksResult<Prepared<TIn, TOut>>.Failure(violations);
        }

        var claimed = row.Value!.UsesIdempotency ? await ClaimKeyAsync(context, ct).ConfigureAwait(false) : BksResult<bool>.Success(true);
        return claimed.IsSuccess
            ? BksResult<Prepared<TIn, TOut>>.Success(new Prepared<TIn, TOut>(admission, context, row.Value, envelope, input))
            : BksResult<Prepared<TIn, TOut>>.Failure(claimed.Errors);
    }

    private async Task<BksResult<CatalogEntry>> AuthorizeAndReadCatalogAsync<TIn>(ExecutionRequest<TIn> request, CancellationToken ct)
    {
        var authorized = await ports.Authorizer.AuthorizeAsync(request.Identity, request.Code, CompleteMask, ct).ConfigureAwait(false);
        if (!authorized.IsSuccess || !authorized.Value)
        {
            TransactionTelemetry.TagRefusal(
                authorized.Error?.Message ?? string.Empty,
                [request.Identity.Subject, request.Identity.ApproverId, request.Header.DeviceId]);
            return BksResult<CatalogEntry>.Failure(TransactionErrors.NotAuthorized());
        }

        BksResult<CatalogEntry> row;
        using (var step = PipelineStep.Open(BksDiagnostics.CatalogResolveSpanName, request.Code))
        {
            row = step.Close(await ports.Catalog.ReadAsync(request.Code, ct).ConfigureAwait(false));
        }

        return row.IsSuccess && row.Value!.UsesIdempotency && string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? BksResult<CatalogEntry>.Failure(TransactionErrors.KeyRequired(request.Code))
            : row;
    }

    private async Task<BksResult<bool>> ClaimKeyAsync(BksTransactionContext context, CancellationToken ct)
    {
        using var step = PipelineStep.Open(BksDiagnostics.Step20SpanName, context.TransactionCode);
        using var activity = TransactionTelemetry.StartKeyCheck(context.IdempotencyKey);
        var claimed = await ClaimAsync(context, activity, ct).ConfigureAwait(false);
        if (!claimed.IsSuccess)
        {
            TransactionTelemetry.MarkFailure(activity);
        }

        return step.Close(claimed);
    }

    private async Task<BksResult<bool>> ClaimAsync(BksTransactionContext context, Activity? activity, CancellationToken ct)
    {
        var outcome = await ports.Keys.ReadAsync(context, ct).ConfigureAwait(false);
        if (!outcome.IsSuccess)
        {
            return BksResult<bool>.Failure(outcome.Errors);
        }

        var found = outcome.Value!;
        activity?.SetTag(BksDiagnostics.IdempotencyOutcomeTag, found.Outcome);

        if (found.Outcome != 0)
        {
            return BksResult<bool>.Failure(TransactionErrors.KeyAlreadyUsed(context.TransactionCode));
        }

        var rows = await ports.Keys.RequestAsync(context, ct).ConfigureAwait(false);
        if (!rows.IsSuccess)
        {
            return BksResult<bool>.Failure(rows.Errors);
        }

        return rows.Value == 0
            ? BksResult<bool>.Failure(TransactionErrors.KeyAlreadyUsed(context.TransactionCode))
            : BksResult<bool>.Success(true);
    }

    private async Task<BksResult<TOut>> RunExecutorAsync<TIn, TOut>(Prepared<TIn, TOut> prepared, CancellationToken ct)
    {
        var (context, row) = (prepared.Context, prepared.Row);
        using var step = PipelineStep.Open(BksDiagnostics.Step40SpanName, context.TransactionCode);
        var gateway = new ActionGateway(context, row, ports.Runner, contract);
        var executor = ports.ExecutorOf(prepared.Admission.ExecutorType);
        var result = await prepared.Admission.Binding.RunAsync(executor, prepared.Envelope, prepared.Input, gateway, ct).ConfigureAwait(false);
        if (!result.IsSuccess && row.UsesIdempotency && gateway.ExecutedTransactionId is null && !IsTimeout(result))
        {
            await ports.Keys.FailAsync(context, result.Errors[0], ct).ConfigureAwait(false);
        }

        return step.Close(row.WritesLog && gateway.ExecutedTransactionId is { } id ? result with { TransactionId = id } : result);
    }

    // Tempo esgotado deixa o desfecho em aberto: a chave fica em 1 para a apuração.
    private static bool IsTimeout<TOut>(BksResult<TOut> result) => result.Errors[0].Code == BksErrorCodes.SptTimeout;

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

    private BksResult<TOut> Report<TOut>(Activity? activity, BksResult<TOut> result)
    {
        if (result.IsSuccess)
        {
            return result;
        }

        var reported = AddReportable(result);
        TransactionTelemetry.RecordFailure(activity, reported.Errors);
        return reported;
    }

    private BksResult<TOut> AddReportable<TOut>(BksResult<TOut> failure) =>
        failure.Errors.Any(error => error.Type == BksErrorType.Business)
            ? failure
            : BksResult<TOut>.Failure([.. failure.Errors, Reportable()]) with { TransactionId = failure.TransactionId };

    private BksError Reportable() =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, options.DefaultFailureCode, options.DefaultFailureMessage);

    private sealed record Admission<TIn, TOut>(Type ExecutorType, ITransactionBinding<TIn, TOut> Binding);

    private sealed record Prepared<TIn, TOut>(
        Admission<TIn, TOut> Admission,
        BksTransactionContext Context,
        CatalogEntry Row,
        BksTransactionEnvelope<TOut> Envelope,
        BksActionMessage Input);
}
