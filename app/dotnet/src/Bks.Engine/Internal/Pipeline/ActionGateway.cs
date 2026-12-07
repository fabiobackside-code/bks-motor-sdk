using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>As chamadas à <c>spt</c> de uma transação: amarra cada action ao seu <c>BksSptCall</c>, guarda a chamada e compensa.</summary>
internal sealed class ActionGateway(
    BksTransactionContext context, CatalogEntry row, ISptRunner runner, MessageContract contract, IdempotencyStep? keys = null)
{
    private bool _confirmed;

    /// <summary>Verdadeiro quando a regra mora na <c>spt</c> e a base não chama o <c>ApplyRuleAsync</c>.</summary>
    public bool RuleInSpt => row.RuleInSpt;

    /// <summary>O id que o <c>Execute</c> devolveu; nulo enquanto a <c>spt</c> do <c>Execute</c> não respondeu com sucesso.</summary>
    public long? ExecutedTransactionId { get; private set; }

    /// <summary>A saída que a <c>spt</c> do <c>Execute</c> devolveu, como texto JSON; nula sem saída.</summary>
    public string? ExecutedOutput { get; private set; }

    /// <summary>Verdadeiro no modo pendente: o executor para depois do <c>Execute</c>.</summary>
    public bool StopsAfterExecute => context.Mode == BksExecutionMode.Pending;

    /// <summary>A action da decisão: <c>Confirm</c> no modo de confirmar, <c>Cancel</c> nos demais.</summary>
    public BksAction Decision => context.Mode == BksExecutionMode.ConfirmPending ? BksAction.Confirm : BksAction.Cancel;

    /// <summary>Retoma a pendente: as actions seguintes levam o NSU dela.</summary>
    public void Resume(long transactionSeqLogId) => ExecutedTransactionId = transactionSeqLogId;

    /// <summary>A causa do <c>Cancel</c> quando a chamada é cancelada entre o <c>Execute</c> e o <c>Confirm</c>.</summary>
    public BksError CancellationCause { get; } = TransactionErrors.CallCancelled();

    /// <summary>Verdadeiro quando a falha pede o <c>Cancel</c>: depois do <c>Execute</c> commitado, sem tempo esgotado.</summary>
    public bool ShouldCompensate(BksError? cause) =>
        ExecutedTransactionId is not null
        && cause?.Code != BksErrorCodes.SptTimeout
        && !(_confirmed && (cause is null || cause.Code == BksErrorCodes.OutputViolatesOutputSchema));

    /// <summary>Chama o <c>Cancel</c> do executor quando a falha pede, com token vivo, e devolve a falha, mais o <c>50204</c> se ele falhar.</summary>
    public async Task<BksResult<TOut>> CompensateAsync<TEnvelope, TValidation, TOut>(
        BksTransactionalExecutor<TEnvelope, TValidation, TOut> executor, TEnvelope envelope, BksResult<TOut> failure, CancellationToken ct)
        where TEnvelope : BksTransactionEnvelope<TOut>
    {
        var cause = failure.Errors[0];
        if (!ShouldCompensate(cause))
        {
            return failure;
        }

        var live = ct.IsCancellationRequested ? CancellationToken.None : ct;
        BksResult<TOut> cancelled;
        try
        {
            var call = Bind<TOut>(BksAction.Cancel, envelope.ToCancelMessage(cause));
            cancelled = call.Checked(await executor.CancelThroughAsync(envelope, cause, call.Call, live).ConfigureAwait(false));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            cancelled = BksResult<TOut>.Failure(TransactionErrors.CompensationFailed());
        }

        if (cancelled.IsSuccess)
        {
            return failure;
        }

        await RecordFailedCancelAsync(live).ConfigureAwait(false);
        return BksResult<TOut>.Failure([.. failure.Errors, TransactionErrors.CompensationFailed()]);
    }

    private Task RecordFailedCancelAsync(CancellationToken ct) =>
        keys is null || !row.UsesIdempotency || string.IsNullOrWhiteSpace(context.IdempotencyKey)
            ? Task.CompletedTask
            : keys.RecordFailedCancelAsync(context, TransactionErrors.CompensationFailed(), ct);

    /// <summary>Amarra a action à sua chamada: guarda o uso, compõe a máscara, abre o span, chama o runner e traduz a resposta.</summary>
    public ActionCall<T> Bind<T>(BksAction action, BksActionMessage message)
    {
        var guard = new CallGuard();
        return new ActionCall<T>(action, guard, async ct =>
        {
            if (!guard.TryEnter())
            {
                return BksResult<T>.Failure(TransactionErrors.SecondCall(action));
            }

            var shape = ActionMask.Compose(action, row, context.ReversalOf);
            if (!shape.IsSuccess)
            {
                return BksResult<T>.Failure(shape.Errors);
            }

            using var activity = TransactionTelemetry.StartSpt(row.SptName, action);
            var ran = await runner.RunAsync(CallOf(action, shape.Value!, message), ct).ConfigureAwait(false);
            var replied = ran.IsSuccess ? await TranslateReplyAsync<T>(action, ran.Value!, ct).ConfigureAwait(false) : BksResult<T>.Failure(ran.Errors);
            if (!replied.IsSuccess)
            {
                TransactionTelemetry.MarkFailure(activity);
            }

            return replied;
        });
    }

    private async Task<BksResult<T>> TranslateReplyAsync<T>(BksAction action, SptOutcome outcome, CancellationToken ct)
    {
        Record(action, outcome);
        var violations = await OutputViolationsAsync(action, outcome, ct).ConfigureAwait(false);
        return violations.Count > 0 ? BksResult<T>.Failure(violations) : SptReply.Translate<T>(action, row, outcome);
    }

    private SptCall CallOf(BksAction action, ActionShape shape, BksActionMessage message) => new(
        context,
        row.SptName,
        shape.Mask,
        action == BksAction.Validate || action == BksAction.Execute ? 0 : ExecutedTransactionId ?? 0,
        shape.ExpectedStatus,
        shape.TargetStatus,
        shape.ContextJson,
        message.ToJson(),
        row.TimeoutSeconds);

    private void Record(BksAction action, SptOutcome outcome)
    {
        if (outcome.Status != 0)
        {
            return;
        }

        if (action == BksAction.Execute)
        {
            ExecutedTransactionId = outcome.TransactionSeqLogId;
            ExecutedOutput = outcome.PayloadOut;
        }

        _confirmed |= action == BksAction.Confirm;
    }

    private Task<IReadOnlyList<BksError>> OutputViolationsAsync(BksAction action, SptOutcome outcome, CancellationToken ct) =>
        outcome.Status == 0 && (action == BksAction.Execute || action == BksAction.Confirm) && !string.IsNullOrWhiteSpace(outcome.PayloadOut)
            ? contract.CheckOutputAsync(row, outcome.PayloadOut, ct)
            : Task.FromResult<IReadOnlyList<BksError>>([]);
}
