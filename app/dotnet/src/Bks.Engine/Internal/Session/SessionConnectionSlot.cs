using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Session;

/// <summary>O lugar, no escopo da sessão, de onde os adaptadores pedem a conexão dela.</summary>
internal sealed class SessionConnectionSlot : ISessionConnection
{
    private SessionConnection? _connection;

    /// <summary>Amarra a conexão da sessão ao escopo; uma vez só.</summary>
    public SessionConnection Bind(SessionConnection connection)
    {
        if (Interlocked.CompareExchange(ref _connection, connection, null) is not null)
        {
            throw new InvalidOperationException("O escopo já tem a conexão de uma sessão.");
        }

        return connection;
    }

    public Task<BksResult<IDatabaseConnection>> GetAsync(CancellationToken ct) =>
        (_connection ?? throw new InvalidOperationException("O escopo não tem sessão aberta.")).GetAsync(ct);
}
