using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Npgsql;

namespace Bks.Engine.Internal.Database.PostgreSql;

/// <summary>Abre a conexão Npgsql da sessão; a falha do driver vira erro tipado.</summary>
internal sealed class PostgreSqlConnector : IDatabaseConnector
{
    public async Task<BksResult<IDatabaseConnection>> OpenAsync(BksSecret connectionString, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(connectionString);
        var connection = new NpgsqlConnection(connectionString.Reveal());
        try
        {
            await connection.OpenAsync(ct).ConfigureAwait(false);
            return BksResult<IDatabaseConnection>.Success(new PostgreSqlConnection(connection));
        }
        catch (Exception exception) when (PostgreSqlErrors.IsDriverFailure(exception))
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            return BksResult<IDatabaseConnection>.Failure(PostgreSqlErrors.Unreachable(exception));
        }
    }
}

/// <summary>A conexão Npgsql aberta da sessão; o descarte a devolve ao pool.</summary>
internal sealed class PostgreSqlConnection(NpgsqlConnection connection) : IDatabaseConnection
{
    public NpgsqlConnection Npgsql { get; } = connection;

    /// <summary>A conexão Npgsql por trás da porta; conexão de outro tipo é defeito de composição.</summary>
    public static PostgreSqlConnection Of(IDatabaseConnection connection) =>
        connection as PostgreSqlConnection
        ?? throw new InvalidOperationException($"O adaptador PostgreSQL recebeu uma conexão {connection?.GetType().Name ?? "nula"}.");

    public ValueTask DisposeAsync() => Npgsql.DisposeAsync();
}
