using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Pipeline;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>A base comum dos executores, âncora do registro; o consumidor deriva de <see cref="BksTransactionalExecutor{TEnvelope, TValidation, TOut}"/>.</summary>
/// <typeparam name="TEnvelope">O envelope da transação.</typeparam>
/// <typeparam name="TOut">A saída da transação.</typeparam>
public abstract class BksExecutor<TEnvelope, TOut>
    where TEnvelope : BksTransactionEnvelope<TOut>
{
    private protected BksExecutor()
    {
    }

    internal abstract Task<BksResult<TOut>> RunAsync(TEnvelope envelope, BksActionMessage input, ActionGateway gateway, CancellationToken ct);

    internal abstract Task<BksResult<TOut>> DecideAsync(TEnvelope envelope, TOut executed, ActionGateway gateway, CancellationToken ct);
}
