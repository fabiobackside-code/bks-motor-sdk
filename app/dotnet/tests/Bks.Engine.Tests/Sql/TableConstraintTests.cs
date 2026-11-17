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
            (transaction_code, version, spt_name, input_schema, output_schema, active, timeout_seconds)
        VALUES
            ('note', {version}, 'bks_sample.spt_sample_note', {EmptySchema}, {EmptySchema}, true, {timeoutSeconds})
        """;
}
