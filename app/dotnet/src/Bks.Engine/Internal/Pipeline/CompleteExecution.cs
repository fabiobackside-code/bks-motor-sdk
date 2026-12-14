using System;
using System.Collections.Generic;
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
using Bks.Engine.Internal.Session;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>O núcleo dos modos completo, pendente, de estorno e de avaliação: registro, uso concorrente, autorização, catálogo, contexto, contrato, <c>[10]</c>, <c>[20]</c> e <c>[40]</c>.</summary>
internal sealed class CompleteExecution(
    BksEngineOptions options,
    TransactionRegistry registry,
    MessageContract contract,
    ExecutionPorts ports,
    BksSession mark)
{
    private const BksAction CompleteMask = BksAction.Validate | BksAction.Execute | BksAction.Confirm;

    private readonly ReversalCheck _reversal = new(ports.Log);

    internal TransactionRegistry Registry => registry;

    internal MessageContract Contract => contract;

    internal ExecutionPorts Ports => ports;

    internal BksSession Mark => mark;

    public async Task<BksResult<TOut>> ExecuteAsync<TIn, TOut>(ExecutionRequest<TIn> request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var activity = OperationTelemetry.Start(
            TransactionTelemetry.OperationOf(request.Mode), request.Code, registry.Find(request.Code) is not null, request.Identity.Channel);
        var admitted = Admit<TIn, TOut>(request);
        if (!admitted.IsSuccess)
        {
            return Report(activity, BksResult<TOut>.Failure(admitted.Errors));
        }

        try
        {
            var prepared = await PrepareAsync(request, admitted.Value!, ct).ConfigureAwait(false);
            var result = !prepared.IsSuccess
                ? BksResult<TOut>.Failure(prepared.Errors)
                : prepared.Value!.Answer ?? await RunExecutorAsync(prepared.Value, ct).ConfigureAwait(false);
            return Report(activity, result);
        }
        catch (Exception exception) when (CallCancellation.IsFailure(exception, ct))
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

        if (ReversalCheck.RouteRefusal(request.Code, registration.ReversesCode, request.Mode) is { } misrouted)
        {
            return BksResult<Admission<TIn, TOut>>.Failure(misrouted);
        }

        return mark.TryEnter()
            ? BksResult<Admission<TIn, TOut>>.Success(new Admission<TIn, TOut>(registration.ExecutorType, binding, registration.ReversesCode, registration.Steps))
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

        var checkedOriginal = request.Mode == BksExecutionMode.Reverse
            ? await _reversal.CheckAsync(request, admission.Reverses, row.Value!, options.TenantId, ct).ConfigureAwait(false)
            : BksResult<bool>.Success(true);
        if (!checkedOriginal.IsSuccess)
        {
            return BksResult<Prepared<TIn, TOut>>.Failure(checkedOriginal.Errors);
        }

        var context = ContextOf(request, row.Value!);
        var envelope = admission.Binding.CreateEnvelope(new BksEnvelopeSeed(context, request.Code), request.Input);
        var input = envelope.ToInputMessage();
        var violations = await CheckInputAsync(request, admission.Steps, row.Value!, input, ct).ConfigureAwait(false);
        if (violations.Count > 0)
        {
            return BksResult<Prepared<TIn, TOut>>.Failure(violations);
        }

        var claims = row.Value!.UsesIdempotency && request.Mode != BksExecutionMode.Evaluate;
        var answer = claims ? await ports.Keys.ClaimAsync<TOut>(context, ct).ConfigureAwait(false) : null;
        return BksResult<Prepared<TIn, TOut>>.Success(new Prepared<TIn, TOut>(admission, context, row.Value, envelope, input, answer));
    }

    private async Task<IReadOnlyList<BksError>> CheckInputAsync<TIn>(
        ExecutionRequest<TIn> request, TransactionSteps steps, CatalogEntry row, BksActionMessage input, CancellationToken ct)
    {
        var violations = await contract.CheckAsync(row, input, ct).ConfigureAwait(false);
        return violations.Count > 0
            ? violations
            : await InputValidation.RunAsync(ports, steps.ValidationType, request, ct).ConfigureAwait(false);
    }

    /// <summary>Autoriza a máscara do modo e lê a linha ativa do catálogo, com as recusas do modo.</summary>
    internal async Task<BksResult<CatalogEntry>> AuthorizeAndReadCatalogAsync<TIn>(ExecutionRequest<TIn> request, CancellationToken ct)
    {
        var row = await AuthorizeAndReadAsync(request, MaskOf(request.Mode), ct).ConfigureAwait(false);
        return row.IsSuccess ? Admitted(request, row.Value!) : row;
    }

    /// <summary>Autoriza a máscara da execução completa e lê o catálogo; o código sem <c>writes_log</c> recusa com <c>40011</c>.</summary>
    internal async Task<BksResult<CatalogEntry>> AuthorizeAndReadLoggedCatalogAsync<TIn>(ExecutionRequest<TIn> request, CancellationToken ct)
    {
        var row = await AuthorizeAndReadAsync(request, CompleteMask, ct).ConfigureAwait(false);
        return row.IsSuccess && !row.Value!.WritesLog ? BksResult<CatalogEntry>.Failure(TransactionErrors.OperationRequiresLog(request.Code)) : row;
    }

    private async Task<BksResult<CatalogEntry>> AuthorizeAndReadAsync<TIn>(ExecutionRequest<TIn> request, BksAction mask, CancellationToken ct)
    {
        var authorized = await ports.Authorizer.AuthorizeAsync(request.Identity, request.Code, mask, ct).ConfigureAwait(false);
        if (!authorized.IsSuccess || !authorized.Value)
        {
            TransactionTelemetry.TagRefusal(
                authorized.Error?.Message ?? string.Empty,
                [request.Identity.Subject, request.Identity.ApproverId, request.Header.DeviceId]);
            return BksResult<CatalogEntry>.Failure(TransactionErrors.NotAuthorized());
        }

        using var step = PipelineStep.Open(BksDiagnostics.CatalogResolveSpanName, request.Code);
        return step.Close(await ports.Catalog.ReadAsync(request.Code, ct).ConfigureAwait(false));
    }

    private static BksAction MaskOf(BksExecutionMode mode) => mode switch
    {
        BksExecutionMode.ConfirmPending => BksAction.Confirm,
        BksExecutionMode.CancelPending => BksAction.Cancel,
        BksExecutionMode.Evaluate => BksAction.Validate,
        _ => CompleteMask,
    };

    private static BksResult<CatalogEntry> Admitted<TIn>(ExecutionRequest<TIn> request, CatalogEntry row)
    {
        if (request.Mode is not (BksExecutionMode.Complete or BksExecutionMode.Evaluate) && !row.WritesLog)
        {
            return BksResult<CatalogEntry>.Failure(TransactionErrors.OperationRequiresLog(request.Code));
        }

        return request.Mode is BksExecutionMode.Complete or BksExecutionMode.Pending
            && row.UsesIdempotency && string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? BksResult<CatalogEntry>.Failure(TransactionErrors.KeyRequired(request.Code))
            : BksResult<CatalogEntry>.Success(row);
    }

    private async Task<BksResult<TOut>> RunExecutorAsync<TIn, TOut>(Prepared<TIn, TOut> prepared, CancellationToken ct)
    {
        var (context, row) = (prepared.Context, prepared.Row);
        using var step = PipelineStep.Open(BksDiagnostics.Step40SpanName, context.TransactionCode);
        var gateway = new ActionGateway(context, row, ports.Runner, contract, ports.Keys);
        var executor = ports.ExecutorOf(prepared.Admission.ExecutorType);
        BksResult<TOut> result;
        try
        {
            result = await prepared.Admission.Binding.RunAsync(executor, prepared.Envelope, prepared.Input, gateway, ct).ConfigureAwait(false);
        }
        // Antes do commit do Execute, a exceção vira 50002 para a chave concluir em 3; o cancelamento da chamada sobe.
        catch (Exception exception) when (CallCancellation.IsFailure(exception, ct) && gateway.ExecutedTransactionId is null)
        {
            TransactionTelemetry.TagException(exception);
            result = BksResult<TOut>.Failure(TransactionErrors.Unexpected());
        }

        await SettleKeyAsync(context, row, gateway, result, ct).ConfigureAwait(false);
        var outcome = step.Close(row.WritesLog && gateway.ExecutedTransactionId is { } id ? result with { TransactionSeqLogId = id } : result);
        step.Dispose();
        return context.Mode == BksExecutionMode.Evaluate
            ? outcome
            : await PostProcessing.RunAsync(
                ports, prepared.Admission.Steps, new PostTarget<TOut>(prepared.Admission.Binding, executor, prepared.Envelope, gateway), outcome, ct)
                .ConfigureAwait(false);
    }

    // A chave conclui em 3 na falha antes do commit do Execute e vai a 4 depois do Execute pendente, já sem o token da chamada.
    private async Task SettleKeyAsync<TOut>(BksTransactionContext context, CatalogEntry row, ActionGateway gateway, BksResult<TOut> result, CancellationToken ct)
    {
        var keyed = row.UsesIdempotency && context.Mode != BksExecutionMode.Evaluate;
        if (!result.IsSuccess && keyed && gateway.ExecutedTransactionId is null && !gateway.ExecuteUnanswered && !IsTimeout(result))
        {
            await ports.Keys.FailAsync(context, result.Errors[0], ct).ConfigureAwait(false);
        }

        if (result.IsSuccess && gateway.StopsAfterExecute && row.UsesIdempotency && gateway.ExecutedTransactionId is { } pending)
        {
            await ports.Keys.AwaitDecisionAsync(context, pending, gateway.ExecutedOutput, CancellationToken.None).ConfigureAwait(false);
        }
    }

    // Tempo esgotado deixa o desfecho em aberto: a chave fica em 1 para a apuração.
    private static bool IsTimeout<TOut>(BksResult<TOut> result) => result.Errors[0].Code == BksErrorCodes.SptTimeout;

    /// <summary>O contexto da transação, montado uma vez depois do catálogo.</summary>
    internal BksTransactionContext ContextOf<TIn>(ExecutionRequest<TIn> request, CatalogEntry row) => new()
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
        Mode = request.Mode,
        TransactionSeqLogId = request.TransactionSeqLogId,
        ReversalOf = request.Original?.TransactionSeqLogId,
    };

    /// <summary>Devolve o sucesso como veio; na falha, acrescenta o par reportável e marca o span.</summary>
    internal BksResult<TOut> Report<TOut>(OperationTelemetry operation, BksResult<TOut> result)
    {
        TransactionTelemetry.TagTransaction(operation.Activity, result.TransactionSeqLogId ?? (result.Value as BksTransactionState)?.TransactionSeqLogId);
        if (result.IsSuccess)
        {
            operation.Report(true, null);
            return result;
        }

        var reported = AddReportable(result);
        TransactionTelemetry.RecordFailure(operation.Activity, reported.Errors);
        operation.Report(false, reported.Errors[0].Type);
        return reported;
    }

    private BksResult<TOut> AddReportable<TOut>(BksResult<TOut> failure) =>
        failure.Errors.Any(error => error.Type == BksErrorType.Business)
            ? failure
            : BksResult<TOut>.Failure([.. failure.Errors, Reportable()]) with { TransactionSeqLogId = failure.TransactionSeqLogId };

    private BksError Reportable() =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, options.DefaultFailureCode, options.DefaultFailureMessage);

    private sealed record Admission<TIn, TOut>(Type ExecutorType, ITransactionBinding<TIn, TOut> Binding, string? Reverses, TransactionSteps Steps);

    private sealed record Prepared<TIn, TOut>(
        Admission<TIn, TOut> Admission,
        BksTransactionContext Context,
        CatalogEntry Row,
        BksTransactionEnvelope<TOut> Envelope,
        BksActionMessage Input,
        BksResult<TOut>? Answer);
}
