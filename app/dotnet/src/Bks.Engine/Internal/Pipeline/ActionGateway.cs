using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>As chamadas à <c>spt</c> de uma transação: amarra cada action ao seu <c>BksSptCall</c> e guarda a chamada.</summary>
internal sealed class ActionGateway(BksTransactionContext context, CatalogEntry row, ISptRunner runner)
{
    private const BksAction Transitioners = BksAction.Execute | BksAction.Confirm | BksAction.Cancel;

    /// <summary>Verdadeiro quando a regra mora na <c>spt</c> e a base não chama o <c>ApplyRuleAsync</c>.</summary>
    public bool RuleInSpt => row.RuleInSpt;

    /// <summary>O id que o <c>Execute</c> devolveu; nulo enquanto a <c>spt</c> do <c>Execute</c> não respondeu com sucesso.</summary>
    public long? ExecutedTransactionId { get; private set; }

    /// <summary>Roda a action com a chamada amarrada a ela; a segunda chamada vira <c>50202</c>, e a transição sem chamada, <c>50201</c>.</summary>
    public async Task<BksResult<T>> RunAsync<T>(BksAction action, BksActionMessage message, Func<BksSptCall<T>, Task<BksResult<T>>> act)
    {
        var guard = new CallGuard();
        var result = await act(Bind<T>(guard, action, message));
        if (guard.Repeated)
        {
            return BksResult<T>.Failure(TransactionErrors.SecondCall(action));
        }

        return result.IsSuccess && !guard.Called && (action & Transitioners) != 0
            ? BksResult<T>.Failure(TransactionErrors.TransitionWithoutCall(action))
            : result;
    }

    private BksSptCall<T> Bind<T>(CallGuard guard, BksAction action, BksActionMessage message) => async ct =>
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

        var ran = await runner.RunAsync(CallOf(action, shape.Value!, message), ct);
        if (!ran.IsSuccess)
        {
            return BksResult<T>.Failure(ran.Errors);
        }

        Record(action, ran.Value!);
        return SptReply.Translate<T>(action, row.WritesLog, ran.Value!);
    };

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
        if (action == BksAction.Execute && outcome.Status == 0)
        {
            ExecutedTransactionId = outcome.TransactionId;
        }
    }

    private sealed class CallGuard
    {
        private int _calls;

        public bool Called => _calls > 0;

        public bool Repeated => _calls > 1;

        public bool TryEnter() => Interlocked.Increment(ref _calls) == 1;
    }
}
