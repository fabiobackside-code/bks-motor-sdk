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
        await LogAsync(connection, new LogCall(2, ExecuteRegister, "k-1", TransactionId: id, Output: """{"note_id": 7}"""));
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

        var byKey = await RecoverAsync(connection, null, "k-1");

        Assert.Equal(true, byKey["p_found"]);
        Assert.Equal(id, byKey["p_transaction_id"]);
        Assert.Equal(byId["p_created_at"], byKey["p_created_at"]);

        var missing = await RecoverAsync(connection, id + 1000);

        Assert.Equal(false, missing["p_found"]);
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
