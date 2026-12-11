using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>A validação pura da entrada, antes da chave e da <c>spt</c>; não lê o banco nem chama sistema externo.</summary>
/// <typeparam name="TIn">A entrada da transação.</typeparam>
public abstract class BksValidationStep<TIn>
{
    /// <summary>Cria a etapa; as dependências entram pelo construtor de quem deriva.</summary>
    protected BksValidationStep()
    {
    }

    /// <summary>Valida a entrada; a falha devolve os erros que a recusam.</summary>
    protected abstract Task<BksResult<bool>> ValidateAsync(TIn input, CancellationToken ct);

    internal Task<BksResult<bool>> RunAsync(TIn input, CancellationToken ct) => ValidateAsync(input, ct);
}
