using System.Threading.Tasks;
using Npgsql;
using NpgsqlTypes;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class IdempotencyRoutineTests(PostgreSqlFixture fixture)
{
    private const string Tenant = "acme";
    private const string Channel = "wallet";
    private const string Key = "k-1";
    private const short ExecuteAction = 2;

    private readonly SqlTestKit _kit = new(fixture);

    public static TheoryData<short[], short> StatusToOutcome => new()
    {
        { [], 0 },
        { [1], 3 },
        { [1, 2], 1 },
        { [1, 3], 2 },
        { [4], 4 },
    };

    [Theory]
    [MemberData(nameof(StatusToOutcome))]
    public async Task FcnIdempotency_TranslatesTheKeyStatus(short[] writes, short outcome)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        foreach (var status in writes)
        {
            await WriteKeyAsync(connection, Tenant, status, error: status == 3 ? """{"code": 60150}""" : null);
        }

        var actual = await ScalarAsync<short>(connection,
            "SELECT outcome FROM bks.fcn_idempotency(p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => 'k-1')");

        Assert.Equal(outcome, actual);
    }

    [Fact]
    public async Task SpxIdempotency_WritesStateAndAppendsOneAttemptPerCall()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        await WriteKeyAsync(connection, Tenant, 1);
        await WriteKeyAsync(connection, Tenant, 4);
        await WriteKeyAsync(connection, Tenant, 2, rawData: """{"note": 1}""");

        Assert.Equal(2, await ScalarAsync<int>(connection, "SELECT status FROM bks.idempotency WHERE tenant_id = 'acme'"));
        Assert.True(await ScalarAsync<bool>(connection, "SELECT completed_at IS NOT NULL FROM bks.idempotency WHERE tenant_id = 'acme'"));
        Assert.True(await ScalarAsync<bool>(connection, """SELECT raw_data = '{"note": 1}'::jsonb FROM bks.idempotency WHERE tenant_id = 'acme'"""));
        Assert.Equal("1,2,3", await ScalarAsync<string>(connection,
            "SELECT string_agg(sequence::text, ',' ORDER BY sequence) FROM bks.idempotency_attempt WHERE tenant_id = 'acme'"));
    }

    [Fact]
    public async Task SpxIdempotency_ThrowsOnConcludedKey_AndChangesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, Tenant, 1);
        await WriteKeyAsync(connection, Tenant, 2, rawData: """{"note": 1}""");

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => WriteKeyAsync(connection, Tenant, 3, error: """{"code": 60150}"""));

        Assert.Equal(PostgresErrorCodes.InvalidParameterValue, exception.SqlState);
        Assert.Equal(2, await ScalarAsync<int>(connection, "SELECT status FROM bks.idempotency WHERE tenant_id = 'acme'"));
        Assert.True(await ScalarAsync<bool>(connection, "SELECT error IS NULL FROM bks.idempotency WHERE tenant_id = 'acme'"));
        Assert.Equal(2L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.idempotency_attempt WHERE tenant_id = 'acme'"));
    }

    [Fact]
    public async Task SpxIdempotency_ThrowsOnConclusionOfAbsentKey_AndWritesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var exception = await Assert.ThrowsAsync<PostgresException>(
            () => WriteKeyAsync(connection, Tenant, 2, rawData: """{"note": 1}"""));

        Assert.Equal(PostgresErrorCodes.InvalidParameterValue, exception.SqlState);
        Assert.Equal(0L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.idempotency WHERE tenant_id = 'acme'"));
        Assert.Equal(0L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.idempotency_attempt WHERE tenant_id = 'acme'"));
    }

    [Fact]
    public async Task SpxIdempotency_KeepsTheSameKeyApart_PerTenant()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        await WriteKeyAsync(connection, "acme", 1);
        await WriteKeyAsync(connection, "beta", 1);

        Assert.Equal(2L, await ScalarAsync<long>(connection,
            "SELECT count(*) FROM bks.idempotency WHERE channel = 'wallet' AND idempotency_key = 'k-1'"));
    }

    private static async Task WriteKeyAsync(NpgsqlConnection connection, string tenant, short status, string? rawData = null, string? error = null)
    {
        await using var command = new NpgsqlCommand("""
            CALL bks.spx_idempotency(
                p_tenant_id => @tenant, p_channel => @channel, p_idempotency_key => @key,
                p_transaction_code => @code, p_action => @action, p_status => @status,
                p_transaction_id => @transaction_id, p_raw_data => @raw_data, p_error => @error)
            """, connection);
        command.Parameters.AddWithValue("tenant", tenant);
        command.Parameters.AddWithValue("channel", Channel);
        command.Parameters.AddWithValue("key", Key);
        command.Parameters.AddWithValue("code", "note");
        command.Parameters.AddWithValue("action", NpgsqlDbType.Smallint, ExecuteAction);
        command.Parameters.AddWithValue("status", NpgsqlDbType.Smallint, status);
        command.Parameters.AddWithValue("transaction_id", NpgsqlDbType.Bigint, System.DBNull.Value);
        command.Parameters.AddWithValue("raw_data", NpgsqlDbType.Jsonb, (object?)rawData ?? System.DBNull.Value);
        command.Parameters.AddWithValue("error", NpgsqlDbType.Jsonb, (object?)error ?? System.DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static Task<T> ScalarAsync<T>(NpgsqlConnection connection, string sql) => SqlTestKit.ScalarAsync<T>(connection, sql);
}
