using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Sessions;

/// <summary>Abre a sessão de uma unidade de trabalho.</summary>
public interface IBksSessionFactory
{
    /// <summary>Abre a sessão; recusa como resultado, com o erro técnico e o reportável.</summary>
    Task<BksResult<IBksSession>> OpenAsync(BksRequestHeader header, CancellationToken ct);
}
