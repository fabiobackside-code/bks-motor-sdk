using System;
using System.Threading.Tasks;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Sql.SqlRoutines;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class RuntimeRoleTests(PostgreSqlFixture fixture)
{
    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task Runtime_RunsTheSpt_ThroughTheEngineRoutines()
    {
        await using var owner = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await using var runtime = await RuntimeAsync(owner);

        var id = await SampleNoteTests.ExecutedNoteAsync(runtime, "k-r07-1");

        Assert.True(id > 0);
        Assert.Equal(1L, await SqlTestKit.ScalarAsync<long>(runtime, $"SELECT count(*) FROM bks.business_log WHERE transaction_id = {id}"));
    }

    [Theory]
    [InlineData("UPDATE bks.idempotency SET status = 2")]
    [InlineData("UPDATE bks.business_log SET reversed_at = NULL")]
    [InlineData("DELETE FROM bks.idempotency_attempt")]
    [InlineData("INSERT INTO bks.schema_version (version) VALUES ('9.9.9')")]
    [InlineData("CALL bks.spx_grant_runtime('postgres')")]
    public async Task Runtime_CannotWriteTheEngineTables_NorGrant(string sql)
    {
        await using var owner = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await using var runtime = await RuntimeAsync(owner);
        await SampleNoteTests.ExecutedNoteAsync(runtime, "k-r07-2");

        var exception = await Assert.ThrowsAsync<PostgresException>(() => SqlTestKit.ExecuteAsync(runtime, sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
    }

    [Fact]
    public async Task Grant_ToAMissingRole_Raises22023()
    {
        await using var owner = await _kit.CreateInstalledDatabaseAsync();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => SqlTestKit.ExecuteAsync(owner, $"CALL bks.spx_grant_runtime('r_ausente_{Guid.NewGuid():N}')"));

        Assert.Equal(PostgresErrorCodes.InvalidParameterValue, exception.SqlState);
    }

    [Fact]
    public async Task Grant_RunTwice_KeepsTheRuntimeWorking()
    {
        await using var owner = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await using var runtime = await RuntimeAsync(owner);
        await SqlTestKit.ExecuteAsync(owner, $"CALL bks.spx_grant_runtime('{runtime.UserName}')");

        Assert.True(await SampleNoteTests.ExecutedNoteAsync(runtime, "k-r07-3") > 0);
    }

    [Fact]
    public async Task Grant_PinsTheTemporarySchemaLast_InEveryEngineRoutine()
    {
        await using var owner = await _kit.CreateInstalledDatabaseAsync();
        var role = $"r_{Guid.NewGuid():N}";
        await SqlTestKit.ExecuteAsync(owner, $"CREATE ROLE {role}; CALL bks.spx_grant_runtime('{role}');");

        var unpinned = await SqlTestKit.ScalarAsync<long>(owner, """
            SELECT count(*) FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace
            WHERE n.nspname = 'bks' AND p.proname <> 'spx_grant_runtime'
              AND NOT coalesce('search_path=pg_catalog, bks, pg_temp' = ANY (p.proconfig), false)
            """);

        Assert.Equal(0L, unpinned);
    }

    private async Task<NpgsqlConnection> RuntimeAsync(NpgsqlConnection owner)
    {
        var role = $"r_{Guid.NewGuid():N}";
        await SqlTestKit.ExecuteAsync(owner, $"""
            CREATE ROLE {role} LOGIN PASSWORD '{role}';
            CALL bks.spx_grant_runtime('{role}');
            GRANT USAGE ON SCHEMA bks_sample TO {role};
            GRANT EXECUTE ON ALL ROUTINES IN SCHEMA bks_sample TO {role};
            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA bks_sample TO {role};
            GRANT USAGE ON ALL SEQUENCES IN SCHEMA bks_sample TO {role};
            """);
        var builder = new NpgsqlConnectionStringBuilder(fixture.ServerConnectionString)
        {
            Database = owner.Database, Username = role, Password = role, Pooling = false,
        };
        var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        return connection;
    }
}
