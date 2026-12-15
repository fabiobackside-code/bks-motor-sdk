using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Extensibility;

/// <summary>Porta de segredo: de onde vêm a string de conexão e os demais segredos.</summary>
public interface IBksSecretProvider
{
    /// <summary>O segredo de nome <paramref name="name"/>.</summary>
    Task<BksResult<BksSecret>> GetSecretAsync(string name, CancellationToken ct);

    /// <summary>A string de conexão do banco do motor.</summary>
    Task<BksResult<BksSecret>> GetConnectionStringAsync(CancellationToken ct);
}
