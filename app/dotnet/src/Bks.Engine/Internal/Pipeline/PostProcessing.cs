using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>A etapa <c>[50]</c>: o crítico roda na sessão antes da resposta e desfaz a transação quando falha; o não crítico, em segundo plano e em escopo próprio.</summary>
internal static class PostProcessing
{
    /// <summary>A resposta depois do pós: a do executor ou a da decisão, ou a falha do crítico, com o desfazer quando há o que desfazer.</summary>
    public static async Task<BksResult<TOut>> RunAsync<TOut>(
        ExecutionPorts ports, TransactionSteps steps, PostTarget<TOut> target, BksResult<TOut> outcome, CancellationToken ct)
    {
        if (steps.PostProcessingType is not { } type)
        {
            return outcome;
        }

        if (!steps.PostProcessingCritical)
        {
            Detach(ports.OpenScope, type, target, outcome);
            return outcome;
        }

        var decision = DecisionOf(target, outcome);
        var processed = await RunCriticalAsync(() => ports.ExecutorOf(type), target, outcome, decision, ct).ConfigureAwait(false);
        var answered = decision.Response is { } decided ? decided with { TransactionSeqLogId = outcome.TransactionSeqLogId } : outcome;
        return processed.IsSuccess ? answered : await FailedAsync(target, answered, processed, ct).ConfigureAwait(false);
    }

    private static async Task<BksResult<bool>> RunCriticalAsync<TOut>(
        Func<object> resolve, PostTarget<TOut> target, BksResult<TOut> outcome, BksPendingDecision<TOut> decision, CancellationToken ct)
    {
        try
        {
            return await RunStepAsync(resolve, target, outcome, decision, true, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested && outcome.IsSuccess && target.Gateway.CanUndo)
        {
            Report(target.Envelope.Code, await target.UndoAsync([TransactionErrors.CallCancelled(), TransactionErrors.CriticalPostProcessingFailed()], CancellationToken.None)
                .ConfigureAwait(false));
            throw;
        }
    }

    private static async Task<BksResult<TOut>> FailedAsync<TOut>(
        PostTarget<TOut> target, BksResult<TOut> answered, BksResult<bool> processed, CancellationToken ct)
    {
        var id = answered.TransactionSeqLogId;
        if (target.Envelope.Context.Mode == BksExecutionMode.CancelPending)
        {
            return BksResult<TOut>.Failure([TransactionErrors.CancelledByDecision(), .. processed.Errors]) with { TransactionSeqLogId = id };
        }

        if (!answered.IsSuccess)
        {
            return BksResult<TOut>.Failure([.. answered.Errors, .. processed.Errors]) with { TransactionSeqLogId = id };
        }

        BksError[] errors = [.. processed.Errors, TransactionErrors.CriticalPostProcessingFailed()];
        var undone = target.Gateway.CanUndo ? Report(target.Envelope.Code, await target.UndoAsync(errors, ct).ConfigureAwait(false)) : BksResult<TOut>.Failure(errors);
        return undone with { TransactionSeqLogId = id };
    }

    private static BksResult<TOut> Report<TOut>(string code, BksResult<TOut> undone)
    {
        var succeeded = undone.Errors.All(error => error.Code != BksErrorCodes.CompensationFailed);
        TransactionTelemetry.RecordAutomaticReversal(succeeded);
        EngineMetrics.CountReversal(code, succeeded);
        return undone;
    }

    private static BksPendingDecision<TOut> DecisionOf<TOut>(PostTarget<TOut> target, BksResult<TOut> outcome) =>
        target.Envelope.Context.Mode == BksExecutionMode.Pending && outcome.IsSuccess && target.Gateway.CanUndo
            ? new BksPendingDecision<TOut>((action, cause, ct) => target.DecideAsync(outcome.Value!, action, cause, ct))
            : new BksPendingDecision<TOut>();

    private static void Detach<TOut>(Func<DetachedScope> openScope, Type type, PostTarget<TOut> target, BksResult<TOut> outcome) =>
        _ = Task.Run(async () =>
        {
            DetachedScope? scope = null;
            try
            {
                await RunStepAsync(() => (scope = openScope()).Resolve(type), target, outcome, new BksPendingDecision<TOut>(), false, CancellationToken.None)
                    .ConfigureAwait(false);
            }
            finally
            {
                if (scope is not null)
                {
                    await scope.DisposeAsync().ConfigureAwait(false);
                }
            }
        });

    private static async Task<BksResult<bool>> RunStepAsync<TOut>(
        Func<object> resolve, PostTarget<TOut> target, BksResult<TOut> outcome, BksPendingDecision<TOut> decision, bool critical, CancellationToken ct)
    {
        using var step = PipelineStep.OpenPostProcessing(target.Envelope.Code, critical);
        try
        {
            return step.Close(await target.Binding.PostProcessAsync(resolve(), target.Envelope, outcome, decision, ct).ConfigureAwait(false));
        }
        // Só o cancelamento do token da chamada sobe; o resto, como o tempo limite de um cliente HTTP, é falha da etapa.
        catch (Exception exception) when (exception is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            TransactionTelemetry.TagException(exception);
            return BksResult<bool>.Failure(TransactionErrors.Unexpected());
        }
    }
}

/// <summary>O que o pós precisa da transação para decidir a pendente e desfazê-la: o registro, o executor, o envelope e o gateway.</summary>
internal sealed record PostTarget<TOut>(IPostProcessingBinding<TOut> Binding, object Executor, BksTransactionEnvelope<TOut> Envelope, ActionGateway Gateway)
{
    public Task<BksResult<TOut>> UndoAsync(IReadOnlyList<BksError> errors, CancellationToken ct) =>
        Binding.UndoAsync(Executor, Envelope, errors, Gateway, ct);

    public Task<BksResult<TOut>> DecideAsync(TOut executed, BksAction decision, BksError cause, CancellationToken ct) =>
        Binding.DecideAsync(Executor, Envelope, executed, decision, cause, Gateway, ct);
}
