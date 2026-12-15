using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Pipeline;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>A decisão da pendente pelo pós-processamento crítico, na mesma requisição e uma vez.</summary>
/// <typeparam name="TOut">A saída da transação.</typeparam>
public sealed class BksPendingDecision<TOut>
{
    private readonly Func<BksAction, BksError, CancellationToken, Task<BksResult<TOut>>>? _decide;
    private int _used;

    internal BksPendingDecision(Func<BksAction, BksError, CancellationToken, Task<BksResult<TOut>>>? decide = null) => _decide = decide;

    /// <summary>A resposta da transação depois da decisão: a saída do <c>Confirm</c>, ou a falha da causa do <c>Cancel</c>; nula sem decisão.</summary>
    internal BksResult<TOut>? Response { get; private set; }

    /// <summary>Confirma a pendente; fora do crítico pendente com sucesso, ou na segunda decisão, recusa com <c>40014</c>.</summary>
    public async Task<BksResult<TOut>> ConfirmAsync(CancellationToken ct)
    {
        if (!TryTake())
        {
            return BksResult<TOut>.Failure(TransactionErrors.PendingDecisionNotAllowed());
        }

        var confirmed = await _decide!(BksAction.Confirm, TransactionErrors.CancelledByDecision(), ct).ConfigureAwait(false);
        Response = confirmed;
        return confirmed;
    }

    /// <summary>Cancela a pendente pela causa; fora do crítico pendente com sucesso, ou na segunda decisão, recusa com <c>40014</c>.</summary>
    public async Task<BksResult<TOut>> CancelAsync(BksError cause, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(cause);
        if (!TryTake())
        {
            return BksResult<TOut>.Failure(TransactionErrors.PendingDecisionNotAllowed());
        }

        var cancelled = await _decide!(BksAction.Cancel, cause, ct).ConfigureAwait(false);
        Response = cancelled.IsSuccess ? BksResult<TOut>.Failure(cause) : BksResult<TOut>.Failure([cause, .. cancelled.Errors]);
        return cancelled;
    }

    private bool TryTake() => _decide is not null && Interlocked.Exchange(ref _used, 1) == 0;
}
