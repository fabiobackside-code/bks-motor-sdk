using System;
using System.IO;
using System.Threading.Tasks;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class VerifyTests(PostgreSqlFixture fixture)
{
    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task Verify_PassesOnTheInstalledBase()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        await RunVerifyAsync(connection);
    }

    [Fact]
    public async Task Verify_NamesTheMissingProcedure()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await SqlTestKit.ExecuteAsync(connection, "DROP PROCEDURE bks.spx_reverse_transaction");

        var exception = await Assert.ThrowsAsync<PostgresException>(() => RunVerifyAsync(connection));

        Assert.Contains("spx_reverse_transaction", exception.MessageText, StringComparison.Ordinal);
    }

    private static async Task RunVerifyAsync(NpgsqlConnection connection)
    {
        var script = await File.ReadAllTextAsync(Path.Combine(SqlTestKit.ScriptRoot, "verify", "verify.sql"));
        await SqlTestKit.ExecuteAsync(connection, script);
    }
}
