using System.Linq;
using System.Threading.Tasks;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class TableConstraintTests(PostgreSqlFixture fixture)
{
    private const string Tenant = "acme";

    private const string EmptySchema = "'{}'";

    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task BusinessLog_RejectsStatusOutsidePAndC()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => SqlTestKit.ExecuteAsync(connection, InsertLog(1, "k-1", "E")));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    [Fact]
    public async Task BusinessLog_RejectsSecondRowForTheSameKey()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await SqlTestKit.ExecuteAsync(connection, InsertLog(1, "k-1", "P"));

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => SqlTestKit.ExecuteAsync(connection, InsertLog(2, "k-1", "P")));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, exception.SqlState);
    }

    [Fact]
    public async Task TransactionCatalog_RejectsSecondActiveRowForTheSameCode()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await SqlTestKit.ExecuteAsync(connection, InsertCatalog(1, 30));

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => SqlTestKit.ExecuteAsync(connection, InsertCatalog(2, 30)));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, exception.SqlState);
    }

    [Fact]
    public async Task TransactionCatalog_RejectsNegativeTimeout()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => SqlTestKit.ExecuteAsync(connection, InsertCatalog(1, -1)));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    [Fact]
    public async Task TransactionCatalog_AcceptsZeroTimeout()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var rows = await SqlTestKit.ExecuteAsync(connection, InsertCatalog(1, 0));

        Assert.Equal(1, rows);
    }

    [Fact]
    public async Task Idempotency_RejectsStatusOutsideOneToFour()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => SqlTestKit.ExecuteAsync(connection, """
                INSERT INTO bks.idempotency (tenant_id, channel, idempotency_key, transaction_code, status, created_at)
                VALUES ('acme', 'wallet', 'k-1', 'note', 5, now())
                """));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    [Fact]
    public async Task BusinessLog_RejectsSecondActiveReversalOfTheSameOriginal()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await SqlTestKit.ExecuteAsync(connection, InsertLog(1, "k-1", "C"));
        await SqlTestKit.ExecuteAsync(connection, InsertLog(2, "k-2", "P", reversalOf: 1));

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => SqlTestKit.ExecuteAsync(connection, InsertLog(3, "k-3", "P", reversalOf: 1)));

        Assert.Equal(PostgresErrorCodes.UniqueViolation, exception.SqlState);
    }

    [Fact]
    public async Task BusinessLog_AcceptsNewReversal_AfterTheFirstIsCancelled()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await SqlTestKit.ExecuteAsync(connection, InsertLog(1, "k-1", "C"));
        await SqlTestKit.ExecuteAsync(connection, InsertLog(2, "k-2", "P", reversalOf: 1, reversed: true));

        var rows = await SqlTestKit.ExecuteAsync(connection, InsertLog(3, "k-3", "P", reversalOf: 1));

        Assert.Equal(1, rows);
        Assert.Equal(2L, await SqlTestKit.ScalarAsync<long>(connection,
            "SELECT count(*) FROM bks.business_log WHERE tenant_id = 'acme' AND reversal_of = 1"));
    }

    [Fact]
    public async Task TransactionCatalog_DeclaresTheThreeFlags_AsBooleanNotNullWithoutDefault()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var columns = await SqlTestKit.ScalarAsync<string>(connection, """
            SELECT coalesce(string_agg(column_name || '|' || data_type || '|' || is_nullable || '|' || coalesce(column_default, ''),
                                       ';' ORDER BY column_name), '')
            FROM information_schema.columns
            WHERE table_schema = 'bks' AND table_name = 'transaction_catalog'
              AND column_name IN ('writes_log', 'uses_idempotency', 'rule_in_spt')
            """);

        Assert.Equal("rule_in_spt|boolean|NO|;uses_idempotency|boolean|NO|;writes_log|boolean|NO|", columns);
    }

    public static TheoryData<bool?, bool?, bool?, string, string?> RefusedFlags => new()
    {
        { null, false, false, PostgresErrorCodes.NotNullViolation, null },
        { true, null, false, PostgresErrorCodes.NotNullViolation, null },
        { true, false, null, PostgresErrorCodes.NotNullViolation, null },
        { false, true, false, PostgresErrorCodes.CheckViolation, "ck_transaction_catalog_idempotency_requires_log" },
    };

    [Theory]
    [MemberData(nameof(RefusedFlags))]
    public async Task TransactionCatalog_RefusesTheFlags(bool? writesLog, bool? usesIdempotency, bool? ruleInSpt, string sqlState, string? constraint)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => SqlTestKit.ExecuteAsync(connection, InsertCatalogWithFlags(writesLog, usesIdempotency, ruleInSpt)));

        Assert.Equal(sqlState, exception.SqlState);
        if (constraint is not null)
        {
            Assert.Equal(constraint, exception.ConstraintName);
        }
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task TransactionCatalog_AcceptsTheFlags(bool writesLog, bool usesIdempotency)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var rows = await SqlTestKit.ExecuteAsync(connection, InsertCatalogWithFlags(writesLog, usesIdempotency, false));

        Assert.Equal(1, rows);
    }

    private static string InsertCatalogWithFlags(bool? writesLog, bool? usesIdempotency, bool? ruleInSpt)
    {
        var flags = new[] { ("writes_log", writesLog), ("uses_idempotency", usesIdempotency), ("rule_in_spt", ruleInSpt) }
            .Where(flag => flag.Item2 is not null)
            .ToList();
        var columns = string.Concat(flags.Select(flag => $", {flag.Item1}"));
        var values = string.Concat(flags.Select(flag => flag.Item2!.Value ? ", true" : ", false"));
        return $"""
            INSERT INTO bks.transaction_catalog
                (transaction_code, version, spt_name, input_schema, output_schema, active, timeout_seconds{columns})
            VALUES
                ('note', 1, 'bks_sample.spt_sample_note', {EmptySchema}, {EmptySchema}, true, 30{values})
            """;
    }

    private static string InsertLog(long transactionId, string key, string status, long? reversalOf = null, bool reversed = false) => $"""
        INSERT INTO bks.business_log
            (tenant_id, transaction_id, channel, idempotency_key, user_id, device_id, transaction_code, status,
             reversal_of, reversed_at, created_at)
        VALUES
            ('{Tenant}', {transactionId}, 'wallet', '{key}', 'u-1', 'dev-1', 'note', '{status}',
             {(reversalOf is null ? "NULL" : reversalOf.ToString())}, {(reversed ? "now()" : "NULL")}, now())
        """;

    private static string InsertCatalog(int version, int timeoutSeconds) => $"""
        INSERT INTO bks.transaction_catalog
            (transaction_code, version, spt_name, input_schema, output_schema, active, timeout_seconds,
             writes_log, uses_idempotency, rule_in_spt)
        VALUES
            ('note', {version}, 'bks_sample.spt_sample_note', {EmptySchema}, {EmptySchema}, true, {timeoutSeconds},
             true, true, false)
        """;
}
