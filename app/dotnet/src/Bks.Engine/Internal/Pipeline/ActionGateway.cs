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
    BksTransactionContext context, CatalogEntry row, ISptRunner runner, MessageContract contract, BksError cancellationCause)
{
    /// <summary>Tempo limite da <c>spt</c>: o desfecho fica em aberto e não compensa.</summary>
    public const int TimeoutCode = 50104;

    private const int OutputViolationCode = 50107;

    private bool _confirmed;

    /// <summary>Verdadeiro quando a regra mora na <c>spt</c> e a base não chama o <c>ApplyRuleAsync</c>.</summary>
    public bool RuleInSpt => row.RuleInSpt;

    /// <summary>O id que o <c>Execute</c> devolveu; nulo enquanto a <c>spt</c> do <c>Execute</c> não respondeu com sucesso.</summary>
    public long? ExecutedTransactionId { get; private set; }

    /// <summary>A causa do <c>Cancel</c> quando a chamada é cancelada entre o <c>Execute</c> e o <c>Confirm</c>.</summary>
    public BksError CancellationCause => cancellationCause;

    /// <summary>Verdadeiro quando a falha pede o <c>Cancel</c>: depois do <c>Execute</c> commitado, sem tempo esgotado.</summary>
    public bool ShouldCompensate(BksError? cause) =>
        ExecutedTransactionId is not null
        && cause?.Code != TimeoutCode
        && !(_confirmed && (cause is null || cause.Code == OutputViolationCode));

    /// <summary>Chama o <c>Cancel</c> quando a falha pede, com token vivo, e devolve a falha, mais o <c>50204</c> se ele falhar.</summary>
    public async Task<BksResult<T>> CompensateAsync<T>(
        BksResult<T> failure,
        Func<BksError, BksActionMessage> message,
        Func<BksError, BksSptCall<T>, CancellationToken, Task<BksResult<T>>> cancel,
        CancellationToken ct)
    {
        var cause = failure.Errors[0];
        if (!ShouldCompensate(cause))
        {
            return failure;
        }

        var live = ct.IsCancellationRequested ? CancellationToken.None : ct;
        BksResult<T> cancelled;
        try
        {
            var call = Bind<T>(BksAction.Cancel, message(cause));
            cancelled = call.Checked(await cancel(cause, call.Call, live));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            cancelled = BksResult<T>.Failure(TransactionErrors.CompensationFailed());
        }

        return cancelled.IsSuccess ? failure : BksResult<T>.Failure([.. failure.Errors, TransactionErrors.CompensationFailed()]);
    }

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

            var shape = ActionMask.Compose(action, row.WritesLog, row.RuleInSpt);
            if (!shape.IsSuccess)
            {
                return BksResult<T>.Failure(shape.Errors);
            }

            using var activity = TransactionTelemetry.StartSpt(row.SptName, action);
            var ran = await runner.RunAsync(CallOf(action, shape.Value!, message), ct);
            var replied = ran.IsSuccess ? Replied<T>(action, ran.Value!) : BksResult<T>.Failure(ran.Errors);
            if (!replied.IsSuccess)
            {
                TransactionTelemetry.MarkFailure(activity);
            }

            return replied;
        });
    }

    private BksResult<T> Replied<T>(BksAction action, SptOutcome outcome)
    {
        Record(action, outcome);
        var violations = OutputViolations(action, outcome);
        return violations.Count > 0 ? BksResult<T>.Failure(violations) : SptReply.Translate<T>(action, row.WritesLog, outcome);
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
            ExecutedTransactionId = outcome.TransactionId;
        }

        _confirmed |= action == BksAction.Confirm;
    }

    private IReadOnlyList<BksError> OutputViolations(BksAction action, SptOutcome outcome) =>
        outcome.Status == 0 && (action == BksAction.Execute || action == BksAction.Confirm) && !string.IsNullOrWhiteSpace(outcome.PayloadOut)
            ? contract.CheckOutput(row, outcome.PayloadOut)
            : [];
}
