using System;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>O envelope da transação: diz a mensagem que cada action leva à <c>spt</c>.</summary>
/// <typeparam name="TOut">A saída da transação.</typeparam>
public abstract class BksTransactionEnvelope<TOut>
{
    /// <summary>Cria o envelope a partir da semente que o motor entrega à fábrica.</summary>
    protected BksTransactionEnvelope(BksEnvelopeSeed seed)
    {
        ArgumentNullException.ThrowIfNull(seed.Context);
        Context = seed.Context;
        Code = seed.Code;
    }

    /// <summary>O contexto da transação.</summary>
    public BksTransactionContext Context { get; }

    internal string Code { get; }

    /// <summary>A mensagem do <c>Validate</c> e do <c>Execute</c>.</summary>
    public abstract BksActionMessage ToInputMessage();

    /// <summary>A mensagem do <c>Confirm</c>; por padrão, a própria saída do <c>Execute</c>.</summary>
    public virtual BksActionMessage ToConfirmMessage(TOut output) => BksActionMessage.Of(output!);

    /// <summary>A mensagem do <c>Cancel</c>; por padrão, a marca de compensação e o erro que a causou.</summary>
    public virtual BksActionMessage ToCancelMessage(BksError cause)
    {
        ArgumentNullException.ThrowIfNull(cause);
        return BksActionMessage.From(new
        {
            Compensation = true,
            Error = new { Type = cause.Type.ToString(), cause.Code, cause.Message, cause.Source, Origin = cause.Origin.ToString() },
        });
    }
}
