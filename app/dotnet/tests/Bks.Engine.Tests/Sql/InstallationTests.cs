using System.Threading.Tasks;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class InstallationTests(PostgreSqlFixture fixture)
{
    public static TheoryData<string, string> ExpectedObjects => new()
    {
        { "bks.schema_version", "table" },
        { "bks.transaction_catalog", "table" },
        { "bks.business_log", "table" },
        { "bks.idempotency", "table" },
        { "bks.idempotency_attempt", "table" },
        { "bks.transaction_id_seq", "sequence" },
        { "bks.fcn_idempotency", "function" },
        { "bks.fcn_idempotency_attempt", "function" },
        { "bks.spx_idempotency", "procedure" },
        { "bks.spx_log_transaction", "procedure" },
        { "bks.spx_recover_transaction", "procedure" },
        { "bks.spx_reverse_transaction", "procedure" },
        { "bks.spx_grant_runtime", "procedure" },
    };

    private readonly SqlTestKit _kit = new(fixture);

    [Theory]
    [MemberData(nameof(ExpectedObjects))]
    public async Task Install_CreatesTheObject(string name, string kind)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        Assert.Equal(kind, await KindOfAsync(connection, name));
    }

    [Theory]
    [InlineData("user_id")]
    [InlineData("device_id")]
    public async Task Install_GivesTheKeyTheOwnerColumns_AsCommentedText(string column)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        Assert.Equal("text|t", await SqlTestKit.ScalarAsync<string>(connection, $"""
            SELECT c.data_type || '|' || (col_description('bks.idempotency'::regclass, c.ordinal_position) IS NOT NULL)::text::char
            FROM information_schema.columns AS c
            WHERE c.table_schema = 'bks' AND c.table_name = 'idempotency' AND c.column_name = '{column}'
            """));
    }

    [Fact]
    public async Task Install_RecoveryReadsTheKeyOwnerAndAge_AndTheSpxIdempotencyTakesThem()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        Assert.Equal("p_key_status,p_key_user_id,p_key_device_id,p_key_age_seconds", await SqlTestKit.ScalarAsync<string>(connection, """
            SELECT string_agg(name, ',' ORDER BY ord)
            FROM pg_proc AS p, unnest(p.proargnames) WITH ORDINALITY AS a(name, ord)
            WHERE p.pronamespace = 'bks'::regnamespace AND p.proname = 'spx_recover_transaction' AND name LIKE 'p\_key\_%'
            """));
        Assert.Equal("p_user_id,p_device_id", await SqlTestKit.ScalarAsync<string>(connection, """
            SELECT string_agg(name, ',' ORDER BY ord)
            FROM pg_proc AS p, unnest(p.proargnames) WITH ORDINALITY AS a(name, ord)
            WHERE p.pronamespace = 'bks'::regnamespace AND p.proname = 'spx_idempotency' AND name IN ('p_user_id', 'p_device_id')
            """));
    }

    [Theory]
    [InlineData("spx_log_transaction", "p_expected_status", "text")]
    [InlineData("spx_idempotency", "p_fail_completed", "boolean")]
    public async Task Install_GivesTheRoutineTheParameter_WithADefault(string routine, string parameter, string type)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        Assert.Equal($"1|{type}", await SqlTestKit.ScalarAsync<string>(connection, $"""
            SELECT count(*) || '|' || coalesce(string_agg(format_type(t, NULL), ','), '')
            FROM pg_proc AS p, unnest(p.proargnames, p.proallargtypes) AS a(name, t)
            WHERE p.pronamespace = 'bks'::regnamespace AND p.proname = '{routine}' AND a.name = '{parameter}'
              AND p.pronargdefaults > 0
            """));
    }

    [Fact]
    public async Task Install_WritesVersion100()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        Assert.Equal("1.0.0", await SqlTestKit.ScalarAsync<string>(connection,
            "SELECT coalesce(string_agg(version, ','), '') FROM bks.schema_version"));
    }

    [Fact]
    public async Task Install_DoesNotApplyTheTemplate()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        Assert.Equal(0L, await SqlTestKit.ScalarAsync<long>(connection,
            "SELECT count(*) FROM pg_proc WHERE proname = 'spt_template'"));
    }

    [Fact]
    public async Task Install_RunTwice_FailsNothing_AndKeepsOneVersionRow()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        await SqlTestKit.InstallAsync(connection);

        Assert.Equal(1L, await SqlTestKit.ScalarAsync<long>(connection, "SELECT count(*) FROM bks.schema_version"));
    }

    private static Task<string> KindOfAsync(NpgsqlConnection connection, string name)
    {
        var parts = name.Split('.');
        return SqlTestKit.ScalarAsync<string>(connection, $"""
            SELECT coalesce((
                SELECT CASE c.relkind WHEN 'r' THEN 'table' WHEN 'S' THEN 'sequence' END
                FROM pg_class AS c JOIN pg_namespace AS n ON n.oid = c.relnamespace
                WHERE n.nspname = '{parts[0]}' AND c.relname = '{parts[1]}'
                UNION ALL
                SELECT CASE p.prokind WHEN 'f' THEN 'function' WHEN 'p' THEN 'procedure' END
                FROM pg_proc AS p JOIN pg_namespace AS n ON n.oid = p.pronamespace
                WHERE n.nspname = '{parts[0]}' AND p.proname = '{parts[1]}'
                LIMIT 1), 'missing')
            """);
    }
}
