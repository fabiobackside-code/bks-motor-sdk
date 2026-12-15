using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Ports;

/// <summary>A conexão da sessão em curso, vista pelos adaptadores do escopo dela.</summary>
internal interface ISessionConnection
{
    Task<BksResult<IDatabaseConnection>> GetAsync(CancellationToken ct);
}
