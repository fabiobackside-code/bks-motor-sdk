using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>O pós-processamento, depois do executor; recebe o resultado dele e não monta a resposta.</summary>
/// <typeparam name="TEnvelope">O envelope da transação.</typeparam>
/// <typeparam name="TOut">A saída da transação.</typeparam>
public abstract class BksPostProcessingStep<TEnvelope, TOut>
    where TEnvelope : BksTransactionEnvelope<TOut>
{
    /// <summary>Cria a etapa; as dependências entram pelo construtor de quem deriva.</summary>
    protected BksPostProcessingStep()
    {
    }

    /// <summary>Processa o resultado do executor; no crítico pendente com sucesso, pode decidir a pendente.</summary>
    protected abstract Task<BksResult<bool>> ProcessAsync(TEnvelope envelope, BksResult<TOut> outcome, BksPendingDecision<TOut> decision, CancellationToken ct);

    internal Task<BksResult<bool>> RunAsync(TEnvelope envelope, BksResult<TOut> outcome, BksPendingDecision<TOut> decision, CancellationToken ct) =>
        ProcessAsync(envelope, outcome, decision, ct);
}
