using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Npgsql;

namespace Bks.Engine.Internal.Database.PostgreSql;

/// <summary>A transação no log, lida por <c>bks.spx_recover_transaction</c>.</summary>
internal sealed class PostgreSqlTransactionLogReader(ISessionConnection session) : ITransactionLogReader
{
    private const string Recover = """
        CALL bks.spx_recover_transaction(p_tenant_id => @tenant, p_transaction_id => @id)
        """;

    public async Task<BksResult<RecordedTransaction?>> ReadAsync(string tenantId, long transactionSeqLogId, CancellationToken ct)
    {
        var connection = await session.GetAsync(ct).ConfigureAwait(false);
        if (!connection.IsSuccess)
        {
            return BksResult<RecordedTransaction?>.Failure(connection.Errors);
        }

        try
        {
            using var command = new NpgsqlCommand(Recover, PostgreSqlConnection.Of(connection.Value!).Npgsql);
            command.Parameters.AddWithValue("tenant", tenantId);
            command.Parameters.AddWithValue("id", transactionSeqLogId);
            using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
            return BksResult<RecordedTransaction?>.Success(
                await reader.ReadAsync(ct).ConfigureAwait(false) && reader.GetFieldValue<bool?>(reader.GetOrdinal("p_found")) == true
                    ? RecordedOf(reader, transactionSeqLogId)
                    : null);
        }
        catch (Exception exception) when (PostgreSqlErrors.IsDriverFailure(exception))
        {
            return BksResult<RecordedTransaction?>.Failure(PostgreSqlErrors.Of(exception));
        }
    }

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
        Text(reader, "p_info_cancel"));

    private static string? Text(NpgsqlDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetValue(ordinal).ToString();
    }
}
