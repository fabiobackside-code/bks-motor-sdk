using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Npgsql;

namespace Bks.Engine.Internal.Database.PostgreSql;

/// <summary>Chama a <c>spt</c> por <c>CALL</c>, com os parâmetros ligados por nome, e devolve o estado que ela deixou.</summary>
internal sealed class PostgreSqlSptRunner(ISessionConnection session) : ISptRunner
{
    public async Task<BksResult<SptOutcome>> RunAsync(SptCall call, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(call);
        var connection = await session.GetAsync(ct).ConfigureAwait(false);
        if (!connection.IsSuccess)
        {
            return BksResult<SptOutcome>.Failure(connection.Errors);
        }

        var command = CommandOf(PostgreSqlConnection.Of(connection.Value!).Npgsql, call);
        await using var commandDisposal = command.ConfigureAwait(false);
        try
        {
            var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
            await using var readerDisposal = reader.ConfigureAwait(false);
            await reader.ReadAsync(ct).ConfigureAwait(false);
            return BksResult<SptOutcome>.Success(new SptOutcome(
                reader.IsDBNull(reader.GetOrdinal("p_status")) ? 0 : reader.GetInt32(reader.GetOrdinal("p_status")),
                TextOf(reader, "p_payload_out"),
                TextOf(reader, "p_error"),
                reader.IsDBNull(reader.GetOrdinal("p_transaction_id")) ? 0 : reader.GetInt64(reader.GetOrdinal("p_transaction_id"))));
        }
        catch (Exception exception) when (PostgreSqlErrors.IsDriverFailure(exception))
        {
            return BksResult<SptOutcome>.Failure(PostgreSqlErrors.Of(exception, call.SptName));
        }
    }

    private static NpgsqlCommand CommandOf(NpgsqlConnection connection, SptCall call)
    {
        var command = new NpgsqlCommand(CallTextOf(call.SptName), connection)
        {
            CommandTimeout = call.TimeoutSeconds,
        };
        AddContext(command, call.Context);
        Add(command, "p_action", "smallint", (short)call.Action);
        Add(command, "p_expected_status", "text", call.ExpectedStatus);
        Add(command, "p_target_status", "text", call.TargetStatus);
        Add(command, "p_transaction_id", "bigint", call.TransactionSeqLogId);
        Add(command, "p_context", "jsonb", call.ContextJson);
        Add(command, "p_payload", "jsonb", call.PayloadJson);
        return command;
    }

    // spt_name chega validado como schema.nome em snake_case: só então entra no texto do CALL.
    private static string CallTextOf(string sptName) => $"""
            CALL {sptName}(
                p_tenant_id => @p_tenant_id, p_user_id => @p_user_id, p_approver_id => @p_approver_id,
                p_channel => @p_channel, p_device_id => @p_device_id, p_transaction_code => @p_transaction_code,
                p_idempotency_key => @p_idempotency_key, p_action => @p_action,
                p_expected_status => @p_expected_status, p_target_status => @p_target_status,
                p_reference_date => @p_reference_date, p_transaction_id => @p_transaction_id,
                p_correlation_id => @p_correlation_id, p_trace_id => @p_trace_id, p_span_id => @p_span_id,
                p_context => @p_context, p_payload => @p_payload,
                p_payload_out => NULL, p_error => NULL, p_status => NULL)
            """;

    private static void AddContext(NpgsqlCommand command, BksTransactionContext context)
    {
        Add(command, "p_tenant_id", "text", context.TenantId);
        Add(command, "p_user_id", "text", context.UserId);
        Add(command, "p_approver_id", "text", context.ApproverId);
        Add(command, "p_channel", "text", context.Channel);
        Add(command, "p_device_id", "text", context.DeviceId);
        Add(command, "p_transaction_code", "text", context.TransactionCode);
        Add(command, "p_idempotency_key", "text", context.IdempotencyKey);
        Add(command, "p_reference_date", "date", context.ReferenceDate);
        Add(command, "p_correlation_id", "uuid", context.CorrelationId);
        Add(command, "p_trace_id", "text", context.TraceId);
        Add(command, "p_span_id", "text", context.SpanId);
    }

    private static void Add(NpgsqlCommand command, string name, string type, object? value) =>
        command.Parameters.Add(new NpgsqlParameter(name, value ?? DBNull.Value) { DataTypeName = type });

    private static string? TextOf(NpgsqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetFieldValue<string>(ordinal);
    }
}
