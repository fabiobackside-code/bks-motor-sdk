using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Extensibility;

/// <summary>Porta de data de referência, resolvida uma vez na abertura da sessão.</summary>
public interface IBksReferenceDateProvider
{
    /// <summary>A data de referência da identidade.</summary>
    Task<BksResult<DateOnly>> GetReferenceDateAsync(BksIdentity identity, CancellationToken ct);
}
