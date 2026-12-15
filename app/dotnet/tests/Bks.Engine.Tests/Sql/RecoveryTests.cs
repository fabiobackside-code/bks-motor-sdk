using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Sql.SqlRoutines;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class RecoveryTests(PostgreSqlFixture fixture)
{
    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task SpxRecoverTransaction_FindsByIdAndByKey_AndReportsMissingId()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await ExecuteStageOneAsync(connection, "k-1", """{"text": "olá"}""");
        await LogAsync(connection, new LogCall(2, ExecuteRegister, "k-1", TransactionSeqLogId: id, Output: """{"note_id": 7}"""));
        await WriteKeyAsync(connection, "k-1", 1, transactionId: id);

        var byId = await RecoverAsync(connection, id);

        Assert.Equal(true, byId["p_found"]);
        Assert.Equal("k-1", byId["p_idempotency_key"]);
        Assert.Equal("u-1", byId["p_user_id"]);
        Assert.Equal("dev-1", byId["p_device_id"]);
        Assert.Equal(TransactionCode, byId["p_transaction_code"]);
        Assert.Equal("P", Convert.ToString(byId["p_status"], System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal((short)1, byId["p_key_status"]);
        using (var info = JsonDocument.Parse((string)byId["p_info_execute"]!))
        {
            Assert.Equal("olá", info.RootElement.GetProperty("input").GetProperty("text").GetString());
            Assert.Equal(7, info.RootElement.GetProperty("output").GetProperty("note_id").GetInt32());
        }

        Assert.Null(byId["p_info_confirm"]);
        Assert.Null(byId["p_info_cancel"]);

        var byKey = await RecoverAsync(connection, null, "k-1");

        Assert.Equal(true, byKey["p_found"]);
        Assert.Equal(id, byKey["p_transaction_id"]);
        Assert.Equal(byId["p_created_at"], byKey["p_created_at"]);

        var missing = await RecoverAsync(connection, id + 1000);

        Assert.Equal(false, missing["p_found"]);
    }

    [Fact]
    public async Task SpxRecoverTransaction_ReturnsTheExecuteInputAndTheDecisionOutputs_AndWritesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var confirmed = await ExecuteStageOneAsync(connection, "k-1", """{"text": "olá"}""");
        await LogAsync(connection, new LogCall(1, ConfirmRegister, null, TransactionSeqLogId: confirmed, Input: """{"approve": true}"""));
        await LogAsync(connection, new LogCall(2, ConfirmRegister, null, TransactionSeqLogId: confirmed, Output: """{"confirmed": 1}"""));
        var cancelled = await ExecuteStageOneAsync(connection, "k-2", """{"text": "tchau"}""");
        await LogAsync(connection, new LogCall(1, CancelRegister, null, TransactionSeqLogId: cancelled, Input: "{}"));
        await LogAsync(connection, new LogCall(2, CancelRegister, null, TransactionSeqLogId: cancelled, Output: """{"cancelled": 2}"""));
        var before = await SnapshotAsync(connection);

        var afterConfirm = await RecoverAsync(connection, confirmed);
        var afterCancel = await RecoverAsync(connection, cancelled);

        Assert.Equal("olá", Json(afterConfirm, "p_info_execute").GetProperty("input").GetProperty("text").GetString());
        Assert.Equal(1, Json(afterConfirm, "p_info_confirm").GetProperty("output").GetProperty("confirmed").GetInt32());
        Assert.True(Json(afterConfirm, "p_info_confirm").GetProperty("input").GetProperty("approve").GetBoolean());
        Assert.Null(afterConfirm["p_info_cancel"]);
        Assert.Equal("tchau", Json(afterCancel, "p_info_execute").GetProperty("input").GetProperty("text").GetString());
        Assert.Equal(2, Json(afterCancel, "p_info_cancel").GetProperty("output").GetProperty("cancelled").GetInt32());
        Assert.Null(afterCancel["p_info_confirm"]);
        Assert.Equal(before, await SnapshotAsync(connection));
    }

    [Fact]
    public async Task SpxRecoverTransaction_ByKeyWithoutLogRow_ReturnsTheKeyStateOwnerAndAge_AndWritesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await WriteKeyAsync(connection, "k-1", 1, userId: "u-1", deviceId: "dev-1");
        await AgeKeyAsync(connection, "k-1", 45);
        var before = await SnapshotAsync(connection);

        var row = await RecoverAsync(connection, null, "k-1");

        Assert.Equal(false, row["p_found"]);
        Assert.Equal("k-1", row["p_idempotency_key"]);
        Assert.Equal(Channel, row["p_channel"]);
        Assert.Equal((short)1, row["p_key_status"]);
        Assert.Equal("u-1", row["p_key_user_id"]);
        Assert.Equal("dev-1", row["p_key_device_id"]);
        Assert.InRange(Assert.IsType<long>(row["p_key_age_seconds"]), 45, 120);
        Assert.Null(row["p_user_id"]);
        Assert.Equal(before, await SnapshotAsync(connection));
    }

    [Fact]
    public async Task SpxRecoverTransaction_ByKeyWithoutLogRow_ReportsAFailedKey()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, "k-1", 1, userId: "u-1", deviceId: "dev-1");
        await WriteKeyAsync(connection, "k-1", 3, error: """{"code": 60150}""");

        var row = await RecoverAsync(connection, null, "k-1");

        Assert.Equal(false, row["p_found"]);
        Assert.Equal((short)3, row["p_key_status"]);
        Assert.Equal("u-1", row["p_key_user_id"]);
        Assert.Equal("dev-1", row["p_key_device_id"]);
    }

    [Fact]
    public async Task SpxRecoverTransaction_WithoutKeyAndWithoutLogRow_ReturnsNoKeyState()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var row = await RecoverAsync(connection, null, "k-none");

        Assert.Equal(false, row["p_found"]);
        Assert.Null(row["p_key_status"]);
        Assert.Null(row["p_key_user_id"]);
        Assert.Null(row["p_key_device_id"]);
        Assert.Null(row["p_key_age_seconds"]);
    }

    [Fact]
    public async Task SpxRecoverTransaction_WithTheLogRow_ReturnsTheKeyOwnerAndAgeToo()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, "k-1", 1, userId: "u-1", deviceId: "dev-1");
        var id = await ExecuteStageOneAsync(connection, "k-1");
        await AgeKeyAsync(connection, "k-1", 30);

        var row = await RecoverAsync(connection, id);

        Assert.Equal(true, row["p_found"]);
        Assert.Equal((short)1, row["p_key_status"]);
        Assert.Equal("u-1", row["p_key_user_id"]);
        Assert.Equal("dev-1", row["p_key_device_id"]);
        Assert.InRange(Assert.IsType<long>(row["p_key_age_seconds"]), 30, 120);
    }

    [Fact]
    public async Task FcnIdempotencyAttempt_ReturnsTheTrailInOrder_AndNothingForAKeyWithoutTrail()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, "k-1", 1, transactionId: 10);
        await WriteKeyAsync(connection, "k-1", 4);
        await WriteKeyAsync(connection, "k-1", 2, rawData: """{"note": 1}""");

        var trail = await AttemptsAsync(connection, "k-1");

        Assert.Equal(["1:1", "2:4", "3:2"], trail.ConvertAll(row => $"{row["sequence"]}:{row["status"]}"));
        Assert.All(trail, row =>
        {
            Assert.Equal((short)Execute, row["action"]);
            Assert.Equal(10L, row["transaction_id"]);
            Assert.Null(row["code"]);
            Assert.Null(row["message"]);
            Assert.NotNull(row["created_at"]);
        });
        Assert.Empty(await AttemptsAsync(connection, "k-2"));
    }

    private static JsonElement Json(IReadOnlyDictionary<string, object?> row, string parameter)
    {
        Assert.True(row.TryGetValue(parameter, out var value), parameter);
        using var document = JsonDocument.Parse(Assert.IsType<string>(value));
        return document.RootElement.Clone();
    }

    private static async Task<List<Dictionary<string, object?>>> AttemptsAsync(NpgsqlConnection connection, string key)
    {
        await using var command = new NpgsqlCommand($"""
            SELECT sequence, action, status, transaction_id, code, message, created_at
            FROM bks.fcn_idempotency_attempt(p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => '{key}')
            """, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<Dictionary<string, object?>>();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string, object?>(StringComparer.Ordinal);
            for (var column = 0; column < reader.FieldCount; column++)
            {
                row[reader.GetName(column)] = await reader.IsDBNullAsync(column) ? null : reader.GetValue(column);
            }

            rows.Add(row);
        }

        return rows;
    }
}
