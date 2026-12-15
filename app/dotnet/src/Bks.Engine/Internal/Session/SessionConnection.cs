using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Internal.Session;

/// <summary>A conexão da sessão: abre na primeira vez que é pedida e fecha no descarte.</summary>
internal sealed class SessionConnection(BksSecret connectionString, IServiceProvider services) : IAsyncDisposable
{
    private IDatabaseConnection? _connection;

    /// <summary>Verdadeiro depois que a conexão foi aberta.</summary>
    public bool IsOpen => _connection is not null;

    // Sem trava própria: a marca de chamada em curso da sessão impede dois pedidos ao mesmo tempo.
    /// <summary>A conexão aberta, criada no primeiro pedido.</summary>
    public async Task<BksResult<IDatabaseConnection>> GetAsync(CancellationToken ct)
    {
        if (_connection is not null)
        {
            return BksResult<IDatabaseConnection>.Success(_connection);
        }

        var opened = await services.GetRequiredService<IDatabaseConnector>().OpenAsync(connectionString, ct).ConfigureAwait(false);
        if (opened.IsSuccess)
        {
            _connection = opened.Value;
        }

        return opened;
    }

    public async ValueTask DisposeAsync()
    {
        var connection = Interlocked.Exchange(ref _connection, null);
        if (connection is not null)
        {
            await connection.DisposeAsync().ConfigureAwait(false);
        }
    }
}
