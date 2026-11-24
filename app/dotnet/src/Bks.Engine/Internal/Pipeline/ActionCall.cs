using System.Threading;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>A chamada à <c>spt</c> amarrada a uma action; o <c>Checked</c> confere a resposta contra o uso da chamada.</summary>
internal sealed record ActionCall<T>(BksAction Action, CallGuard Guard, BksSptCall<T> Call)
{
    private const BksAction Transitioners = BksAction.Execute | BksAction.Confirm | BksAction.Cancel;

    /// <summary>A segunda chamada vira <c>50202</c>, e a transição que respondeu sem chamar, <c>50201</c>.</summary>
    public BksResult<T> Checked(BksResult<T> result)
    {
        if (Guard.Repeated)
        {
            return BksResult<T>.Failure(TransactionErrors.SecondCall(Action));
        }

        return result.IsSuccess && !Guard.Called && (Action & Transitioners) != 0
            ? BksResult<T>.Failure(TransactionErrors.TransitionWithoutCall(Action))
            : result;
    }
}

/// <summary>Conta as vezes que a chamada de uma action foi usada.</summary>
internal sealed class CallGuard
{
    private int _calls;

    public bool Called => _calls > 0;

    public bool Repeated => _calls > 1;

    public bool TryEnter() => Interlocked.Increment(ref _calls) == 1;
}
