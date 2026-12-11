using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Npgsql;
using NpgsqlTypes;

namespace Bks.Engine.Tests.Sql;

/// <summary>Os argumentos de uma chamada a <c>bks.spx_log_transaction</c>; o cabeçalho é o do cenário.</summary>
internal sealed record LogCall(
    short Stage,
    short Action,
    string? Key,
    long? TransactionSeqLogId = null,
    string? Channel = SqlRoutines.Channel,
    string Tenant = SqlRoutines.Tenant,
    string? Input = null,
    string? Output = null,
    string? Error = null,
    DateOnly? ReferenceDate = null,
    long? ReversalOf = null,
    string? ExpectedStatus = null);

/// <summary>Chama as rotinas do motor por parâmetro nomeado e lê a linha de saída delas.</summary>
internal static class SqlRoutines
{
    public const string Tenant = "acme";
    public const string Channel = "wallet";
    public const string TransactionCode = "note";

    public const short Validate = 1;
    public const short Execute = 2;
    public const short Confirm = 4;
    public const short Cancel = 8;
    public const short Register = 16;

    public const short ExecuteRegister = Execute | Register;
    public const short ConfirmRegister = Confirm | Register;
    public const short CancelRegister = Cancel | Register;

    public static readonly DateOnly ReferenceDate = new(2026, 11, 17);

    /// <summary>Uma chamada a <c>bks.spx_log_transaction</c>; devolve a linha de saída pelo nome do parâmetro.</summary>
    public static async Task<IReadOnlyDictionary<string, object?>> LogAsync(NpgsqlConnection connection, LogCall call)
    {
        var expected = call.ExpectedStatus is null ? string.Empty : ", p_expected_status => @expected_status";
        await using var command = new NpgsqlCommand($"""
            CALL bks.spx_log_transaction(
                p_stage => @stage, p_action => @action, p_tenant_id => @tenant, p_channel => @channel,
                p_idempotency_key => @key, p_user_id => 'u-1', p_device_id => 'dev-1',
                p_transaction_code => @code, p_approver_id => NULL, p_reference_date => @reference_date,
                p_context => NULL, p_input => @input, p_output => @output, p_error => @error,
                p_reversal_of => @reversal_of, p_transaction_id => @transaction_id, p_rows => NULL{expected})
            """, connection);
        if (call.ExpectedStatus is not null)
        {
            command.Parameters.AddWithValue("expected_status", NpgsqlDbType.Text, call.ExpectedStatus);
        }

        command.Parameters.AddWithValue("stage", NpgsqlDbType.Smallint, call.Stage);
        command.Parameters.AddWithValue("action", NpgsqlDbType.Smallint, call.Action);
        command.Parameters.AddWithValue("tenant", NpgsqlDbType.Text, call.Tenant);
        command.Parameters.AddWithValue("channel", NpgsqlDbType.Text, (object?)call.Channel ?? DBNull.Value);
        command.Parameters.AddWithValue("key", NpgsqlDbType.Text, (object?)call.Key ?? DBNull.Value);
        command.Parameters.AddWithValue("code", NpgsqlDbType.Text, TransactionCode);
        command.Parameters.AddWithValue("reference_date", NpgsqlDbType.Date, (object?)call.ReferenceDate ?? DBNull.Value);
        command.Parameters.AddWithValue("input", NpgsqlDbType.Jsonb, (object?)call.Input ?? DBNull.Value);
        command.Parameters.AddWithValue("output", NpgsqlDbType.Jsonb, (object?)call.Output ?? DBNull.Value);
        command.Parameters.AddWithValue("error", NpgsqlDbType.Jsonb, (object?)call.Error ?? DBNull.Value);
        command.Parameters.AddWithValue("reversal_of", NpgsqlDbType.Bigint, (object?)call.ReversalOf ?? DBNull.Value);
        command.Parameters.AddWithValue("transaction_id", NpgsqlDbType.Bigint, (object?)call.TransactionSeqLogId ?? DBNull.Value);
        return await ReadRowAsync(command);
    }

    /// <summary>O <c>transaction_id</c> de uma transação pendente nova, da etapa 1 do Execute.</summary>
    public static async Task<long> ExecuteStageOneAsync(NpgsqlConnection connection, string key, string? input = null)
    {
        var row = await LogAsync(connection, new LogCall(1, ExecuteRegister, key, Input: input ?? """{"text": "olá"}""", ReferenceDate: ReferenceDate));
        return (long)row["p_transaction_id"]!;
    }

    /// <summary>Uma chamada a <c>bks.spx_recover_transaction</c>, pelo id ou, com id nulo, pela chave.</summary>
    public static async Task<IReadOnlyDictionary<string, object?>> RecoverAsync(
        NpgsqlConnection connection, long? transactionId, string? key = null, string? channel = Channel)
    {
        await using var command = new NpgsqlCommand("""
            CALL bks.spx_recover_transaction(
                p_tenant_id => @tenant, p_transaction_id => @transaction_id,
                p_channel => @channel, p_idempotency_key => @key)
            """, connection);
        command.Parameters.AddWithValue("tenant", NpgsqlDbType.Text, Tenant);
        command.Parameters.AddWithValue("transaction_id", NpgsqlDbType.Bigint, (object?)transactionId ?? DBNull.Value);
        command.Parameters.AddWithValue("channel", NpgsqlDbType.Text, (object?)channel ?? DBNull.Value);
        command.Parameters.AddWithValue("key", NpgsqlDbType.Text, (object?)key ?? DBNull.Value);
        return await ReadRowAsync(command);
    }

    /// <summary>Uma chamada a uma <c>spt</c> com a assinatura do template; devolve a linha de saída dela.</summary>
    public static async Task<IReadOnlyDictionary<string, object?>> SptAsync(
        NpgsqlConnection connection, string procedure, short action, string? key, string payload, long? transactionId = null,
        string? context = null, string? expectedStatus = null, string? targetStatus = null, string tenant = Tenant)
    {
        await using var command = new NpgsqlCommand($"""
            CALL {procedure}(
                p_tenant_id => @tenant, p_user_id => 'u-1', p_approver_id => NULL, p_channel => @channel,
                p_device_id => 'dev-1', p_transaction_code => @code, p_idempotency_key => @key,
                p_action => @action, p_expected_status => @expected_status, p_target_status => @target_status,
                p_reference_date => @reference_date, p_transaction_id => @transaction_id,
                p_correlation_id => NULL, p_trace_id => NULL, p_span_id => NULL,
                p_context => @context, p_payload => @payload,
                p_payload_out => NULL, p_error => NULL, p_status => NULL)
            """, connection);
        command.Parameters.AddWithValue("tenant", NpgsqlDbType.Text, tenant);
        command.Parameters.AddWithValue("channel", NpgsqlDbType.Text, Channel);
        command.Parameters.AddWithValue("code", NpgsqlDbType.Text, TransactionCode);
        command.Parameters.AddWithValue("key", NpgsqlDbType.Text, (object?)key ?? DBNull.Value);
        command.Parameters.AddWithValue("action", NpgsqlDbType.Smallint, action);
        command.Parameters.AddWithValue("reference_date", NpgsqlDbType.Date, ReferenceDate);
        command.Parameters.AddWithValue("transaction_id", NpgsqlDbType.Bigint, (object?)transactionId ?? DBNull.Value);
        command.Parameters.AddWithValue("payload", NpgsqlDbType.Jsonb, payload);
        command.Parameters.AddWithValue("context", NpgsqlDbType.Jsonb, (object?)context ?? DBNull.Value);
        command.Parameters.AddWithValue("expected_status", NpgsqlDbType.Text, (object?)expectedStatus ?? DBNull.Value);
        command.Parameters.AddWithValue("target_status", NpgsqlDbType.Text, (object?)targetStatus ?? DBNull.Value);
        return await ReadRowAsync(command);
    }

    /// <summary>O nome da <c>spt</c> que o <c>spt_template.sql</c> cria, sem renomear.</summary>
    public const string TemplateSpt = "spt_template";

    /// <summary>Aplica o <c>spt_template.sql</c> tal como está, para chamá-lo como uma <c>spt</c>.</summary>
    public static async Task InstallTemplateAsync(NpgsqlConnection connection)
    {
        var script = Path.Combine(SqlTestKit.ScriptRoot, "templates", "spt_template.sql");
        await using var command = new NpgsqlCommand(await File.ReadAllTextAsync(script), connection);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>As tabelas da nota, do log, da chave e da trilha num texto só, para provar que a chamada não mudou nada.</summary>
    public static Task<string> SnapshotAsync(NpgsqlConnection connection) =>
        SqlTestKit.ScalarAsync<string>(connection, """
            SELECT concat_ws(' | ',
                (SELECT coalesce(jsonb_agg(to_jsonb(n) ORDER BY n.transaction_id), '[]')::text FROM bks_sample.note AS n),
                (SELECT coalesce(jsonb_agg(to_jsonb(l) ORDER BY l.transaction_id), '[]')::text FROM bks.business_log AS l),
                (SELECT coalesce(jsonb_agg(to_jsonb(i) ORDER BY i.idempotency_key), '[]')::text FROM bks.idempotency AS i),
                (SELECT coalesce(jsonb_agg(to_jsonb(a) ORDER BY a.idempotency_key, a.sequence), '[]')::text FROM bks.idempotency_attempt AS a))
            """);

    /// <summary>Uma chamada a <c>bks.spx_reverse_transaction</c>: marca a original, ou desfaz a marca.</summary>
    public static async Task<IReadOnlyDictionary<string, object?>> ReverseAsync(
        NpgsqlConnection connection, long original, long reversal, bool undo = false)
    {
        await using var command = new NpgsqlCommand("""
            CALL bks.spx_reverse_transaction(
                p_tenant_id => @tenant, p_original_transaction_id => @original,
                p_reversal_transaction_id => @reversal, p_undo => @undo)
            """, connection);
        command.Parameters.AddWithValue("tenant", NpgsqlDbType.Text, Tenant);
        command.Parameters.AddWithValue("original", NpgsqlDbType.Bigint, original);
        command.Parameters.AddWithValue("reversal", NpgsqlDbType.Bigint, reversal);
        command.Parameters.AddWithValue("undo", NpgsqlDbType.Boolean, undo);
        return await ReadRowAsync(command);
    }

    /// <summary>Uma chamada a <c>bks.spx_idempotency</c> com a chave do cenário; usuário, dispositivo e o pedido explícito só vão quando pedidos.</summary>
    public static async Task WriteKeyAsync(
        NpgsqlConnection connection, string key, short status, short action = Execute, long? transactionId = null,
        string? rawData = null, string? error = null, string? channel = Channel, string? userId = null, string? deviceId = null,
        bool failCompleted = false)
    {
        var owner = userId is null && deviceId is null ? string.Empty : ", p_user_id => @user_id, p_device_id => @device_id";
        var explicitFailure = failCompleted ? ", p_fail_completed => true" : string.Empty;
        await using var command = new NpgsqlCommand($"""
            CALL bks.spx_idempotency(
                p_tenant_id => @tenant, p_channel => @channel, p_idempotency_key => @key,
                p_transaction_code => @code, p_action => @action, p_status => @status,
                p_transaction_id => @transaction_id, p_raw_data => @raw_data, p_error => @error{owner}{explicitFailure})
            """, connection);
        if (owner.Length > 0)
        {
            command.Parameters.AddWithValue("user_id", NpgsqlDbType.Text, (object?)userId ?? DBNull.Value);
            command.Parameters.AddWithValue("device_id", NpgsqlDbType.Text, (object?)deviceId ?? DBNull.Value);
        }

        command.Parameters.AddWithValue("tenant", NpgsqlDbType.Text, Tenant);
        command.Parameters.AddWithValue("channel", NpgsqlDbType.Text, (object?)channel ?? DBNull.Value);
        command.Parameters.AddWithValue("key", NpgsqlDbType.Text, key);
        command.Parameters.AddWithValue("code", NpgsqlDbType.Text, TransactionCode);
        command.Parameters.AddWithValue("action", NpgsqlDbType.Smallint, action);
        command.Parameters.AddWithValue("status", NpgsqlDbType.Smallint, status);
        command.Parameters.AddWithValue("transaction_id", NpgsqlDbType.Bigint, (object?)transactionId ?? DBNull.Value);
        command.Parameters.AddWithValue("raw_data", NpgsqlDbType.Jsonb, (object?)rawData ?? DBNull.Value);
        command.Parameters.AddWithValue("error", NpgsqlDbType.Jsonb, (object?)error ?? DBNull.Value);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Recua o <c>created_at</c> da chave pelos segundos pedidos, para envelhecê-la.</summary>
    public static Task AgeKeyAsync(NpgsqlConnection connection, string key, int seconds) =>
        SqlTestKit.ExecuteAsync(connection, $"""
            UPDATE bks.idempotency SET created_at = now() - interval '{seconds} seconds' WHERE idempotency_key = '{key}'
            """);

    private static async Task<IReadOnlyDictionary<string, object?>> ReadRowAsync(NpgsqlCommand command)
    {
        await using var reader = await command.ExecuteReaderAsync();
        var row = new Dictionary<string, object?>(StringComparer.Ordinal);
        if (await reader.ReadAsync())
        {
            for (var column = 0; column < reader.FieldCount; column++)
            {
                row[reader.GetName(column)] = await reader.IsDBNullAsync(column) ? null : reader.GetValue(column);
            }
        }

        return row;
    }
}
