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
    public async Task FcnIdempotency_ReturnsTheTransactionCode_AndNullForAnAbsentKey()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, Tenant, 1);

        var present = await ScalarAsync<string>(connection,
            "SELECT transaction_code FROM bks.fcn_idempotency(p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => 'k-1')");
        var absent = await ScalarAsync<bool>(connection,
            "SELECT transaction_code IS NULL AND outcome = 0 FROM bks.fcn_idempotency(p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => 'k-none')");

        Assert.Equal("note", present);
        Assert.True(absent);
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
    public async Task SpxIdempotency_AwaitingDecision_StoresTheTransactionAndRawData_AndTheConclusionReplacesThem()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, Tenant, 1);

        await WriteKeyAsync(connection, Tenant, 4, rawData: """{"transaction_id": 10}""", transactionId: 10);

        Assert.Equal(4, await ScalarAsync<int>(connection, "SELECT status FROM bks.idempotency WHERE tenant_id = 'acme'"));
        Assert.Equal(10L, await ScalarAsync<long>(connection, "SELECT transaction_id FROM bks.idempotency WHERE tenant_id = 'acme'"));
        Assert.True(await ScalarAsync<bool>(connection,
            """SELECT raw_data = '{"transaction_id": 10}'::jsonb FROM bks.idempotency WHERE tenant_id = 'acme'"""));

        await WriteKeyAsync(connection, Tenant, 2, rawData: """{"confirmed": true}""");

        Assert.True(await ScalarAsync<bool>(connection,
            """SELECT raw_data = '{"confirmed": true}'::jsonb AND transaction_id = 10 FROM bks.idempotency WHERE tenant_id = 'acme'"""));
    }

    [Fact]
    public async Task SpxIdempotency_RecordsWhoOpenedTheKey_AndLaterWritesDoNotChangeIt()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        await WriteKeyAsync(connection, Tenant, 1, userId: "u-1", deviceId: "dev-1");

        Assert.Equal("u-1|dev-1", await OwnerAsync(connection));

        await WriteKeyAsync(connection, Tenant, 4, rawData: """{"transaction_id": 10}""", transactionId: 10, userId: "u-2", deviceId: "dev-2");
        await WriteKeyAsync(connection, Tenant, 2, rawData: """{"note": 1}""", userId: "u-3", deviceId: "dev-3");

        Assert.Equal("u-1|dev-1", await OwnerAsync(connection));
    }

    [Fact]
    public async Task SpxIdempotency_RequestOnAnExistingKey_DoesNotReplaceTheOwner()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, Tenant, 1, userId: "u-1", deviceId: "dev-1");

        await WriteKeyAsync(connection, Tenant, 1, userId: "u-2", deviceId: "dev-2");

        Assert.Equal("u-1|dev-1", await OwnerAsync(connection));
    }

    [Fact]
    public async Task SpxIdempotency_AttemptOnly_AppendsTheStepWithTheCurrentStatus_AndLeavesTheKeyAlone()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, Tenant, 1);
        var before = await ScalarAsync<string>(connection, "SELECT to_jsonb(i)::text FROM bks.idempotency AS i WHERE tenant_id = 'acme'");

        var rows = await AttemptOnlyAsync(connection, Key, """{"code": 50204, "message": "A compensação falhou."}""");

        Assert.Equal(1, rows);
        Assert.Equal(before, await ScalarAsync<string>(connection, "SELECT to_jsonb(i)::text FROM bks.idempotency AS i WHERE tenant_id = 'acme'"));
        Assert.Equal("1:2:1:|2:8:1:50204", await ScalarAsync<string>(connection, """
            SELECT string_agg(sequence || ':' || action || ':' || status || ':' || coalesce(code::text, ''), '|' ORDER BY sequence)
              FROM bks.idempotency_attempt WHERE tenant_id = 'acme'
            """));
    }

    [Fact]
    public async Task SpxIdempotency_AttemptOnly_OnAnAbsentKey_WritesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var rows = await AttemptOnlyAsync(connection, "k-none", """{"code": 50204}""");

        Assert.Equal(0, rows);
        Assert.Equal(0L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.idempotency"));
        Assert.Equal(0L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.idempotency_attempt"));
    }

    [Fact]
    public async Task SpxIdempotency_CloseUnlogged_ConcludesAPendingKeyWithoutALogLine()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, Tenant, 1);

        var rows = await CloseUnloggedAsync(connection, Key);

        Assert.Equal(1, rows);
        Assert.Equal("3,60708", await ScalarAsync<string>(connection,
            "SELECT status || ',' || (error ->> 'code') FROM bks.idempotency WHERE tenant_id = 'acme'"));
        Assert.Equal("1:2:1:|2:2:3:60708", await ScalarAsync<string>(connection, """
            SELECT string_agg(sequence || ':' || action || ':' || status || ':' || coalesce(code::text, ''), '|' ORDER BY sequence)
              FROM bks.idempotency_attempt WHERE tenant_id = 'acme'
            """));
    }

    [Fact]
    public async Task SpxIdempotency_CloseUnlogged_WithALogLine_RefusesAndChangesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, Tenant, 1);
        await SqlTestKit.ExecuteAsync(connection, """
            INSERT INTO bks.business_log (tenant_id, transaction_id, channel, idempotency_key, user_id, device_id, transaction_code, status)
            VALUES ('acme', 1, 'wallet', 'k-1', 'u-1', 'dev-1', 'note', 'P')
            """);
        var before = await ScalarAsync<string>(connection, SnapshotSql);

        var rows = await CloseUnloggedAsync(connection, Key);

        Assert.Equal(0, rows);
        Assert.Equal(before, await ScalarAsync<string>(connection, SnapshotSql));
        Assert.Equal(1, await ScalarAsync<int>(connection, "SELECT status FROM bks.idempotency WHERE tenant_id = 'acme'"));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public async Task SpxIdempotency_CloseUnlogged_OnAnotherStatus_RefusesAndChangesNothing(short status)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, Tenant, 1);
        await WriteKeyAsync(connection, Tenant, status, rawData: status == 3 ? null : """{"note": 1}""", error: status == 3 ? """{"code": 60150}""" : null);
        var before = await ScalarAsync<string>(connection, SnapshotSql);

        var rows = await CloseUnloggedAsync(connection, Key);

        Assert.Equal(0, rows);
        Assert.Equal(before, await ScalarAsync<string>(connection, SnapshotSql));
    }

    [Fact]
    public async Task SpxIdempotency_CloseUnlogged_OnAnAbsentKey_RefusesAndWritesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var rows = await CloseUnloggedAsync(connection, "k-none");

        Assert.Equal(0, rows);
        Assert.Equal(0L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.idempotency"));
        Assert.Equal(0L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.idempotency_attempt"));
    }

    private const string SnapshotSql = """
        SELECT concat_ws(' | ',
            (SELECT coalesce(jsonb_agg(to_jsonb(i)), '[]')::text FROM bks.idempotency AS i),
            (SELECT coalesce(jsonb_agg(to_jsonb(a) ORDER BY a.sequence), '[]')::text FROM bks.idempotency_attempt AS a))
        """;

    private static async Task<int?> CloseUnloggedAsync(NpgsqlConnection connection, string key)
    {
        await using var command = new NpgsqlCommand("""
            CALL bks.spx_idempotency(
                p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => @key,
                p_transaction_code => 'note', p_action => 2::smallint, p_status => 3::smallint,
                p_error => '{"code": 60708}'::jsonb, p_rows => NULL, p_close_unlogged => true)
            """, connection);
        command.Parameters.AddWithValue("key", key);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return reader.GetInt32(reader.GetOrdinal("p_rows"));
    }

    private static async Task<int?> AttemptOnlyAsync(NpgsqlConnection connection, string key, string error)
    {
        await using var command = new NpgsqlCommand("""
            CALL bks.spx_idempotency(
                p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => @key,
                p_transaction_code => 'note', p_action => 8::smallint, p_status => 1::smallint,
                p_error => @error, p_rows => NULL, p_attempt_only => true)
            """, connection);
        command.Parameters.AddWithValue("key", key);
        command.Parameters.AddWithValue("error", NpgsqlDbType.Jsonb, error);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return reader.GetInt32(reader.GetOrdinal("p_rows"));
    }

    private static Task<string> OwnerAsync(NpgsqlConnection connection) => ScalarAsync<string>(connection,
        "SELECT coalesce(user_id, '-') || '|' || coalesce(device_id, '-') FROM bks.idempotency WHERE tenant_id = 'acme'");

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
    public async Task SpxIdempotency_FailCompleted_MovesTheSucceededKeyToFailed_WithBothErrors_AndACancelStep()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, Tenant, 1);
        await WriteKeyAsync(connection, Tenant, 2, rawData: """{"note": 1}""", transactionId: 7);

        await FailCompletedAsync(connection);

        Assert.True(await ScalarAsync<bool>(connection, $"""
            SELECT outcome = 2 AND transaction_id = 7 AND error = '{BothErrors}'::jsonb
               AND error -> 0 ->> 'code' = '62902' AND error -> 1 ->> 'code' = '50205'
            FROM bks.fcn_idempotency(p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => 'k-1')
            """));
        Assert.Equal("24|3|50205|3", await ScalarAsync<string>(connection, """
            SELECT a.action || '|' || a.status || '|' || a.code || '|' || (SELECT count(*) FROM bks.idempotency_attempt)
            FROM bks.idempotency_attempt AS a WHERE a.tenant_id = 'acme' ORDER BY a.sequence DESC LIMIT 1
            """));
    }

    [Fact]
    public async Task SpxIdempotency_FailCompleted_OnAFailedKey_Throws22023_AndChangesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, Tenant, 1);
        await WriteKeyAsync(connection, Tenant, 3, error: """{"code": 60150}""");
        var before = await ScalarAsync<string>(connection, SnapshotSql);

        var exception = await Assert.ThrowsAsync<PostgresException>(() => FailCompletedAsync(connection));

        Assert.Equal(PostgresErrorCodes.InvalidParameterValue, exception.SqlState);
        Assert.Equal(before, await ScalarAsync<string>(connection, SnapshotSql));
    }

    private const string BothErrors = """
        [{"type": "Business", "code": 62902, "message": "o pós falhou", "source": "Application"},
         {"type": "Infrastructure", "code": 50205, "message": "o pós-processamento crítico falhou e a transação foi desfeita", "source": "Engine"}]
        """;

    private static async Task FailCompletedAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand("""
            CALL bks.spx_idempotency(
                p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => 'k-1',
                p_transaction_code => 'note', p_action => 24::smallint, p_status => 3::smallint,
                p_error => @error, p_rows => NULL, p_fail_completed => true)
            """, connection);
        command.Parameters.AddWithValue("error", NpgsqlDbType.Jsonb, BothErrors);
        await command.ExecuteNonQueryAsync();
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

    [Fact]
    public async Task SpxIdempotency_ReturnsRows_AndRepeatedStateOneChangesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        Assert.Equal(1, await RequestKeyAsync(connection, 1));
        Assert.Equal(1, await ScalarAsync<int>(connection, "SELECT status FROM bks.idempotency WHERE idempotency_key = 'k-54'"));
        Assert.Equal(1L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.idempotency_attempt WHERE idempotency_key = 'k-54'"));
        var before = await KeyAndTrailAsync(connection);

        Assert.Equal(0, await RequestKeyAsync(connection, 1));
        Assert.Equal(before, await KeyAndTrailAsync(connection));

        Assert.Equal(1, await RequestKeyAsync(connection, 2, rawData: """{"note": 1}"""));
        Assert.Equal(2, await ScalarAsync<int>(connection, "SELECT status FROM bks.idempotency WHERE idempotency_key = 'k-54'"));
    }

    private static async Task<int?> RequestKeyAsync(NpgsqlConnection connection, short status, string? rawData = null)
    {
        await using var command = new NpgsqlCommand("""
            CALL bks.spx_idempotency(
                p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => 'k-54',
                p_transaction_code => 'note', p_action => @action, p_status => @status,
                p_transaction_id => NULL, p_raw_data => @raw_data, p_error => NULL, p_rows => NULL)
            """, connection);
        command.Parameters.AddWithValue("action", NpgsqlDbType.Smallint, ExecuteAction);
        command.Parameters.AddWithValue("status", NpgsqlDbType.Smallint, status);
        command.Parameters.AddWithValue("raw_data", NpgsqlDbType.Jsonb, (object?)rawData ?? System.DBNull.Value);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        var ordinal = reader.GetOrdinal("p_rows");
        return await reader.IsDBNullAsync(ordinal) ? null : reader.GetInt32(ordinal);
    }

    private static Task<string> KeyAndTrailAsync(NpgsqlConnection connection) => ScalarAsync<string>(connection, """
        SELECT concat_ws(' | ',
            (SELECT coalesce(jsonb_agg(to_jsonb(i)), '[]')::text FROM bks.idempotency AS i WHERE i.idempotency_key = 'k-54'),
            (SELECT coalesce(jsonb_agg(to_jsonb(a) ORDER BY a.sequence), '[]')::text FROM bks.idempotency_attempt AS a WHERE a.idempotency_key = 'k-54'))
        """);

    private static async Task WriteKeyAsync(
        NpgsqlConnection connection, string tenant, short status, string? rawData = null, string? error = null,
        long? transactionId = null, string? userId = null, string? deviceId = null)
    {
        var owner = userId is null && deviceId is null ? string.Empty : ", p_user_id => @user_id, p_device_id => @device_id";
        await using var command = new NpgsqlCommand($"""
            CALL bks.spx_idempotency(
                p_tenant_id => @tenant, p_channel => @channel, p_idempotency_key => @key,
                p_transaction_code => @code, p_action => @action, p_status => @status,
                p_transaction_id => @transaction_id, p_raw_data => @raw_data, p_error => @error{owner})
            """, connection);
        if (owner.Length > 0)
        {
            command.Parameters.AddWithValue("user_id", NpgsqlDbType.Text, (object?)userId ?? System.DBNull.Value);
            command.Parameters.AddWithValue("device_id", NpgsqlDbType.Text, (object?)deviceId ?? System.DBNull.Value);
        }

        command.Parameters.AddWithValue("tenant", tenant);
        command.Parameters.AddWithValue("channel", Channel);
        command.Parameters.AddWithValue("key", Key);
        command.Parameters.AddWithValue("code", "note");
        command.Parameters.AddWithValue("action", NpgsqlDbType.Smallint, ExecuteAction);
        command.Parameters.AddWithValue("status", NpgsqlDbType.Smallint, status);
        command.Parameters.AddWithValue("transaction_id", NpgsqlDbType.Bigint, (object?)transactionId ?? System.DBNull.Value);
        command.Parameters.AddWithValue("raw_data", NpgsqlDbType.Jsonb, (object?)rawData ?? System.DBNull.Value);
        command.Parameters.AddWithValue("error", NpgsqlDbType.Jsonb, (object?)error ?? System.DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    private static Task<T> ScalarAsync<T>(NpgsqlConnection connection, string sql) => SqlTestKit.ScalarAsync<T>(connection, sql);
}
