using System;
using System.Linq;
using Bks.Engine.Internal.Ports;
using Npgsql;

namespace Bks.Engine.Internal.Database.PostgreSql;

/// <summary>Exige SSL, salvo quando todo host da string é local.</summary>
internal sealed class PostgreSqlConnectionPolicy : IConnectionPolicy
{
    private static readonly string[] LocalHosts = ["localhost", "127.0.0.1"];

    private static readonly SslMode[] SecureModes = [SslMode.Require, SslMode.VerifyCA, SslMode.VerifyFull];

    public bool Accepts(string connectionString)
    {
        var builder = TryRead(connectionString);
        if (builder is null || string.IsNullOrWhiteSpace(builder.Host) || string.IsNullOrWhiteSpace(builder.Database))
        {
            return false;
        }

        return SecureModes.Contains(builder.SslMode) || IsLocal(builder.Host);
    }

    private static NpgsqlConnectionStringBuilder? TryRead(string connectionString)
    {
        try
        {
            return new NpgsqlConnectionStringBuilder(connectionString);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static bool IsLocal(string hosts) =>
        hosts.Split(',', StringSplitOptions.TrimEntries)
            .Select(host => host.Split(':')[0])
            .All(host => LocalHosts.Contains(host, StringComparer.OrdinalIgnoreCase));
}
