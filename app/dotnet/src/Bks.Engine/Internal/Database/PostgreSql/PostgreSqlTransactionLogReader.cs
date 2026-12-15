using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Npgsql;

namespace Bks.Engine.Internal.Database.PostgreSql;

/// <summary>A transação no log, a chave e a trilha dela, lidas por <c>bks.spx_recover_transaction</c> e pelas funções da chave.</summary>
internal sealed class PostgreSqlTransactionLogReader(ISessionConnection session) : ITransactionLogReader
{
    private const int ActionBits = 15;

    private const string Recover = """
        CALL bks.spx_recover_transaction(p_tenant_id => @tenant, p_transaction_id => @id)
        """;

    private const string RecoverByKey = """
        CALL bks.spx_recover_transaction(p_tenant_id => @tenant, p_channel => @channel::text, p_idempotency_key => @key)
        """;

    private const string KeyCode = """
        SELECT transaction_code FROM bks.fcn_idempotency(@tenant, @channel::text, @key)
        """;

    private const string Trail = """
        SELECT action, status, code, message, created_at FROM bks.fcn_idempotency_attempt(@tenant, @channel::text, @key)
        """;

    public Task<BksResult<RecordedTransaction?>> ReadAsync(string tenantId, long transactionSeqLogId, CancellationToken ct) =>
        RunAsync<RecordedTransaction?>(async database =>
        {
            using var command = new NpgsqlCommand(Recover, database);
            command.Parameters.AddWithValue("tenant", tenantId);
            command.Parameters.AddWithValue("id", transactionSeqLogId);
            using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
            return await reader.ReadAsync(ct).ConfigureAwait(false) && IsFound(reader) ? RecordedOf(reader, transactionSeqLogId) : null;
        }, ct);

    public Task<BksResult<KeyedRead>> ReadByKeyAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct) =>
        RunAsync(async database =>
        {
            var where = new KeyAddress(tenantId, channel, idempotencyKey);
            var (log, key) = await RecoverKeyAsync(database, where, ct).ConfigureAwait(false);
            if (key is not null && log is null)
            {
                key = key with { TransactionCode = await KeyCodeOfAsync(database, where, ct).ConfigureAwait(false) };
            }

            return new KeyedRead(log, key);
        }, ct);

    public Task<BksResult<IReadOnlyList<KeyStep>>> ReadTrailAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct) =>
        RunAsync<IReadOnlyList<KeyStep>>(async database =>
        {
            using var command = AddressedCommand(Trail, database, new KeyAddress(tenantId, channel, idempotencyKey));
            using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
            var steps = new List<KeyStep>();
            while (await reader.ReadAsync(ct).ConfigureAwait(false))
            {
                steps.Add(new KeyStep(
                    (BksAction)(reader.GetInt16(0) & ActionBits),
                    reader.GetInt16(1),
                    reader.IsDBNull(2) ? null : reader.GetInt32(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3),
                    reader.GetFieldValue<DateTimeOffset>(4)));
            }

            return steps;
        }, ct);

    private static async Task<(RecordedTransaction? Log, KeyState? Key)> RecoverKeyAsync(NpgsqlConnection database, KeyAddress address, CancellationToken ct)
    {
        using var command = AddressedCommand(RecoverByKey, database, address);
        using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
        await reader.ReadAsync(ct).ConfigureAwait(false);
        var log = IsFound(reader) ? RecordedOf(reader, reader.GetFieldValue<long>(reader.GetOrdinal("p_transaction_id"))) : null;
        var status = reader.GetFieldValue<short?>(reader.GetOrdinal("p_key_status"));
        var age = reader.GetFieldValue<long?>(reader.GetOrdinal("p_key_age_seconds"));
        var key = status is null
            ? null
            : new KeyState(status.Value, log?.TransactionCode, Text(reader, "p_key_user_id"), Text(reader, "p_key_device_id"), age ?? 0);
        return (log, key);
    }

    private static async Task<string?> KeyCodeOfAsync(NpgsqlConnection database, KeyAddress address, CancellationToken ct)
    {
        using var command = AddressedCommand(KeyCode, database, address);
        return await command.ExecuteScalarAsync(ct).ConfigureAwait(false) as string;
    }

    private static NpgsqlCommand AddressedCommand(string sql, NpgsqlConnection database, KeyAddress address)
    {
        var command = new NpgsqlCommand(sql, database);
        command.Parameters.AddWithValue("tenant", address.Tenant);
        command.Parameters.AddWithValue("channel", (object?)address.Channel ?? DBNull.Value);
        command.Parameters.AddWithValue("key", address.Key);
        return command;
    }

    private async Task<BksResult<T>> RunAsync<T>(Func<NpgsqlConnection, Task<T>> read, CancellationToken ct)
    {
        var connection = await session.GetAsync(ct).ConfigureAwait(false);
        if (!connection.IsSuccess)
        {
            return BksResult<T>.Failure(connection.Errors);
        }

        try
        {
            return BksResult<T>.Success(await read(PostgreSqlConnection.Of(connection.Value!).Npgsql).ConfigureAwait(false));
        }
        catch (Exception exception) when (PostgreSqlErrors.IsDriverFailure(exception))
        {
            return BksResult<T>.Failure(PostgreSqlErrors.Of(exception));
        }
    }

    private static bool IsFound(NpgsqlDataReader reader) => reader.GetFieldValue<bool?>(reader.GetOrdinal("p_found")) == true;

    private static RecordedTransaction RecordedOf(NpgsqlDataReader reader, long transactionSeqLogId) => new(
        transactionSeqLogId,
        Text(reader, "p_transaction_code")!,
        Text(reader, "p_user_id")!,
        Text(reader, "p_device_id")!,
        Text(reader, "p_channel") ?? string.Empty,
        Text(reader, "p_approver_id"),
        Text(reader, "p_idempotency_key"),
        Text(reader, "p_status") == "C",
        !reader.IsDBNull(reader.GetOrdinal("p_reversed_at")),
        reader.GetFieldValue<long?>(reader.GetOrdinal("p_reversal_transaction_id")),
        Text(reader, "p_info_execute"),
        Text(reader, "p_info_confirm"),
        Text(reader, "p_info_cancel"),
        reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("p_created_at")),
        reader.GetFieldValue<DateTimeOffset?>(reader.GetOrdinal("p_completed_at")),
        reader.GetFieldValue<DateOnly?>(reader.GetOrdinal("p_reference_date")),
        reader.GetFieldValue<long?>(reader.GetOrdinal("p_reversal_of")));

    private static string? Text(NpgsqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetValue(ordinal).ToString();
    }

    private sealed record KeyAddress(string Tenant, string? Channel, string Key);
}
