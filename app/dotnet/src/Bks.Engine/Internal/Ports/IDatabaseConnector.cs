using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Ports;

/// <summary>Abre a conexão do banco da chave com a string de conexão da sessão.</summary>
internal interface IDatabaseConnector
{
    Task<BksResult<IDatabaseConnection>> OpenAsync(BksSecret connectionString, CancellationToken ct);
}

/// <summary>Uma conexão aberta; só o adaptador do banco conhece o que há dentro.</summary>
internal interface IDatabaseConnection : IAsyncDisposable;
