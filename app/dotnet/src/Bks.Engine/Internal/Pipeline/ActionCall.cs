using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>A chamada à <c>spt</c> amarrada a uma action; o <c>Checked</c> confere a resposta contra o uso da chamada.</summary>
internal sealed record ActionCall<T>(BksAction Action, CallGuard Guard, BksSptCall<T> Call, CallReply<T> Reply)
{
    private const BksAction Transitioners = BksAction.Execute | BksAction.Confirm | BksAction.Cancel;
    private const BksAction Settlers = BksAction.Confirm | BksAction.Cancel;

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

    /// <summary>Aguarda o corpo da action; depois de a <c>spt</c> do <c>Confirm</c> ou do <c>Cancel</c> responder com sucesso, vale a resposta dela.</summary>
    public async Task<BksResult<T>> SettleAsync(Task<BksResult<T>> body)
    {
        try
        {
            var result = Checked(await body.ConfigureAwait(false));
            return Settled() is { } settled && !result.IsSuccess ? MarkedAfterSpt(settled) : result;
        }
        catch (Exception exception) when (Settled() is not null)
        {
            TransactionTelemetry.TagException(exception);
            return MarkedAfterSpt(Settled()!);
        }
    }

    /// <summary>Verdadeiro quando o sucesso veio sem saída: nulo, ou o padrão do tipo com a <c>spt</c> sem payload.</summary>
    public bool CameEmpty(BksResult<T> result) =>
        result.IsSuccess && (result.Value is null || (Reply.Empty && EqualityComparer<T>.Default.Equals(result.Value, default)));

    private BksResult<T>? Settled() =>
        (Action & Settlers) != 0 && !Guard.Repeated && Reply.Value is { IsSuccess: true } replied ? replied : null;

    private static BksResult<T> MarkedAfterSpt(BksResult<T> settled)
    {
        TransactionTelemetry.MarkFailure(Activity.Current);
        return settled;
    }
}

/// <summary>A resposta da <c>spt</c> à chamada, guardada para valer sobre o corpo da action.</summary>
internal sealed class CallReply<T>
{
    public BksResult<T>? Value { get; set; }

    /// <summary>Verdadeiro quando a <c>spt</c> respondeu com sucesso e sem payload.</summary>
    public bool Empty { get; set; }
}

/// <summary>Conta as vezes que a chamada de uma action foi usada.</summary>
internal sealed class CallGuard
{
    private int _calls;

    public bool Called => _calls > 0;

    public bool Repeated => _calls > 1;

    public bool TryEnter() => Interlocked.Increment(ref _calls) == 1;
}
