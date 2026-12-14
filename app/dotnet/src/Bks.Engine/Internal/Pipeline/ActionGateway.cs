using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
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
    private bool _cancelled;

    /// <summary>Verdadeiro quando a regra mora na <c>spt</c> e a base não chama o <c>ApplyRuleAsync</c>.</summary>
    public bool RuleInSpt => row.RuleInSpt;

    /// <summary>O id que o <c>Execute</c> devolveu; nulo enquanto a <c>spt</c> do <c>Execute</c> não respondeu com sucesso.</summary>
    public long? ExecutedTransactionId { get; private set; }

    /// <summary>Verdadeiro quando a <c>spt</c> do <c>Execute</c> foi chamada e não respondeu: o desfecho fica em aberto.</summary>
    public bool ExecuteUnanswered { get; private set; }

    /// <summary>A saída que a <c>spt</c> do <c>Execute</c> devolveu, como texto JSON; nula sem saída.</summary>
    public string? ExecutedOutput { get; private set; }

    /// <summary>Verdadeiro no modo pendente: o executor para depois do <c>Execute</c>.</summary>
    public bool StopsAfterExecute => context.Mode == BksExecutionMode.Pending;

    /// <summary>Verdadeiro no modo de avaliação: o executor para depois da regra.</summary>
    public bool StopsAfterRule => context.Mode == BksExecutionMode.Evaluate;

    /// <summary>A action da decisão: <c>Confirm</c> no modo de confirmar, <c>Cancel</c> nos demais.</summary>
    public BksAction Decision => context.Mode == BksExecutionMode.ConfirmPending ? BksAction.Confirm : BksAction.Cancel;

    /// <summary>Retoma a pendente: as actions seguintes levam o NSU dela.</summary>
    public void Resume(long transactionSeqLogId) => ExecutedTransactionId = transactionSeqLogId;

    /// <summary>A causa do <c>Cancel</c> quando a chamada é cancelada entre o <c>Execute</c> e o <c>Confirm</c>.</summary>
    public BksError CancellationCause { get; } = TransactionErrors.CallCancelled();

    /// <summary>Verdadeiro quando há o que desfazer: o <c>Execute</c> commitou e nenhum <c>Cancel</c> respondeu com sucesso.</summary>
    public bool CanUndo => ExecutedTransactionId is not null && !_cancelled;

    /// <summary>Verdadeiro quando a falha pede o <c>Cancel</c>: depois do <c>Execute</c> commitado, antes de a <c>spt</c> confirmar, sem tempo esgotado.</summary>
    public bool ShouldCompensate(BksError? cause) =>
        ExecutedTransactionId is not null && cause?.Code != BksErrorCodes.SptTimeout && !_confirmed;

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

        return await CancelledAsync(executor, envelope, cause, envelope.ToCancelMessage(cause), ct).ConfigureAwait(false)
            ? failure
            : BksResult<TOut>.Failure([.. failure.Errors, TransactionErrors.CompensationFailed()]);
    }

    /// <summary>Desfaz pelo <c>Cancel</c> do executor, com a última da coleção como causa e a coleção inteira na mensagem; devolve a coleção, mais o <c>50204</c> se o desfazer falhar.</summary>
    public async Task<BksResult<TOut>> UndoAsync<TEnvelope, TValidation, TOut>(
        BksTransactionalExecutor<TEnvelope, TValidation, TOut> executor, TEnvelope envelope, IReadOnlyList<BksError> errors, CancellationToken ct)
        where TEnvelope : BksTransactionEnvelope<TOut>
    {
        var cause = errors[^1];
        var message = UndoMessage(envelope.ToCancelMessage(cause), errors);
        return await CancelledAsync(executor, envelope, cause, message, ct).ConfigureAwait(false)
            ? BksResult<TOut>.Failure(errors)
            : BksResult<TOut>.Failure([.. errors, TransactionErrors.CompensationFailed()]);
    }

    private async Task<bool> CancelledAsync<TEnvelope, TValidation, TOut>(
        BksTransactionalExecutor<TEnvelope, TValidation, TOut> executor, TEnvelope envelope, BksError cause, BksActionMessage message, CancellationToken ct)
        where TEnvelope : BksTransactionEnvelope<TOut>
    {
        var live = ct.IsCancellationRequested ? CancellationToken.None : ct;
        BksResult<TOut> cancelled;
        try
        {
            var call = Bind<TOut>(BksAction.Cancel, message);
            cancelled = await call.SettleAsync(executor.CancelThroughAsync(envelope, cause, call.Call, live)).ConfigureAwait(false);
        }
        catch (Exception exception) when (CallCancellation.IsFailure(exception, live))
        {
            cancelled = BksResult<TOut>.Failure(TransactionErrors.CompensationFailed());
        }

        if (!cancelled.IsSuccess)
        {
            await RecordFailedCancelAsync(live).ConfigureAwait(false);
        }

        return cancelled.IsSuccess;
    }

    private static BksActionMessage UndoMessage(BksActionMessage cancel, IReadOnlyList<BksError> errors)
    {
        if (JsonNode.Parse(cancel.ToJson()) is not JsonObject body || !body.ContainsKey("error"))
        {
            return cancel;
        }

        body["error"] = new JsonArray([.. errors.Select(ErrorNode)]);
        return BksActionMessage.Of(body);
    }

    private static JsonNode? ErrorNode(BksError error) => JsonSerializer.SerializeToNode(
        new { Type = error.Type.ToString(), error.Code, error.Message, error.Source, Origin = error.Origin.ToString() }, EngineJson.Web);

    private Task RecordFailedCancelAsync(CancellationToken ct) =>
        keys is null || !row.UsesIdempotency || string.IsNullOrWhiteSpace(context.IdempotencyKey)
            ? Task.CompletedTask
            : keys.RecordFailedCancelAsync(context, TransactionErrors.CompensationFailed(), ct);

    /// <summary>Amarra a action à sua chamada: guarda o uso, compõe a máscara, abre o span, chama o runner e traduz a resposta.</summary>
    public ActionCall<T> Bind<T>(BksAction action, BksActionMessage message)
    {
        var guard = new CallGuard();
        var reply = new CallReply<T>();
        return new ActionCall<T>(action, guard, async ct =>
        {
            if (!guard.TryEnter())
            {
                return BksResult<T>.Failure(TransactionErrors.SecondCall(action));
            }

            var shape = ActionMask.Compose(action, row, context.ReversalOf, _confirmed ? BksAction.Confirm : default);
            if (!shape.IsSuccess)
            {
                return BksResult<T>.Failure(shape.Errors);
            }

            using var activity = TransactionTelemetry.StartSpt(row.SptName, action);
            var started = Stopwatch.GetTimestamp();
            ExecuteUnanswered |= action == BksAction.Execute;
            var ran = await runner.RunAsync(CallOf(action, shape.Value!, message), ct).ConfigureAwait(false);
            ExecuteUnanswered &= action != BksAction.Execute;
            var replied = ran.IsSuccess ? await TranslateReplyAsync<T>(action, ran.Value!, ct).ConfigureAwait(false) : BksResult<T>.Failure(ran.Errors);
            TransactionTelemetry.CloseSpt(activity, row.SptName, action, replied.IsSuccess ? null : replied.Errors[0].Type, started);
            reply.Value = replied;
            reply.Empty = replied.IsSuccess && string.IsNullOrWhiteSpace(ran.Value!.PayloadOut);
            return replied;
        }, reply);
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
        _cancelled |= action == BksAction.Cancel;
    }

    private Task<IReadOnlyList<BksError>> OutputViolationsAsync(BksAction action, SptOutcome outcome, CancellationToken ct) =>
        outcome.Status == 0 && (action == BksAction.Execute || action == BksAction.Confirm) && !string.IsNullOrWhiteSpace(outcome.PayloadOut)
            ? contract.CheckOutputAsync(row, outcome.PayloadOut, ct)
            : Task.FromResult<IReadOnlyList<BksError>>([]);
}
