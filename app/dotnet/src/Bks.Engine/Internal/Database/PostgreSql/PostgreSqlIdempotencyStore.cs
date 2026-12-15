using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Dapper;

namespace Bks.Engine.Internal.Database.PostgreSql;

/// <summary>A chave no banco: consulta por <c>bks.fcn_idempotency</c> e escrita por <c>bks.spx_idempotency</c>.</summary>
internal sealed class PostgreSqlIdempotencyStore(ISessionConnection session) : IIdempotencyStore
{
    private const short Execute = (short)BksAction.Execute;
    private const short Pending = 1;
    private const short Failed = 3;
    private const short Awaiting = 4;

    private const string Outcome = """
        SELECT outcome::integer AS Outcome, transaction_code AS TransactionCode, transaction_id AS TransactionSeqLogId,
               raw_data::text AS RawData, error::text AS Error
          FROM bks.fcn_idempotency(@tenant, @channel, @key)
        """;

    private const string Write = """
        CALL bks.spx_idempotency(
            p_tenant_id => @tenant, p_channel => @channel, p_idempotency_key => @key,
            p_transaction_code => @code, p_action => @action, p_status => @status,
            p_transaction_id => @transactionId, p_raw_data => @rawData::jsonb,
            p_error => @error::jsonb, p_user_id => @userId, p_device_id => @deviceId, p_rows => NULL,
            p_attempt_only => @attemptOnly, p_close_unlogged => @closeUnlogged)
        """;

    public async Task<BksResult<KeyOutcome>> ReadAsync(BksTransactionContext context, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        var connection = await session.GetAsync(ct).ConfigureAwait(false);
        if (!connection.IsSuccess)
        {
            return BksResult<KeyOutcome>.Failure(connection.Errors);
        }

        try
        {
            var command = new CommandDefinition(
                Outcome, new { tenant = context.TenantId, channel = context.Channel, key = context.IdempotencyKey }, cancellationToken: ct);
            var row = await PostgreSqlConnection.Of(connection.Value!).Npgsql.QuerySingleOrDefaultAsync<KeyRow>(command).ConfigureAwait(false);
            return BksResult<KeyOutcome>.Success(row is null
                ? KeyOutcome.Absent
                : new KeyOutcome(row.Outcome, row.TransactionCode, row.TransactionSeqLogId, row.RawData, row.Error));
        }
        catch (Exception exception) when (PostgreSqlErrors.IsDriverFailure(exception))
        {
            return BksResult<KeyOutcome>.Failure(PostgreSqlErrors.Of(exception));
        }
    }

    public Task<BksResult<int>> RequestAsync(BksTransactionContext context, CancellationToken ct) =>
        RunAsync(context, new KeyWrite(Pending, null, null, null), ct);

    public Task<BksResult<int>> AwaitDecisionAsync(BksTransactionContext context, long transactionId, string? rawData, CancellationToken ct) =>
        RunAsync(context, new KeyWrite(Awaiting, transactionId, rawData, null), ct);

    public Task<BksResult<int>> FailAsync(BksTransactionContext context, BksError error, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(error);
        return RunAsync(context, new KeyWrite(Failed, null, null, Declared(error)), ct);
    }

    public Task<BksResult<int>> CloseUnloggedAsync(BksTransactionContext context, BksError error, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(error);
        return RunAsync(context, new KeyWrite(Failed, null, null, Declared(error), CloseUnlogged: true), ct);
    }

    public Task<BksResult<int>> RecordAttemptAsync(BksTransactionContext context, BksAction action, BksError error, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(error);
        return RunAsync(context, new KeyWrite(Pending, null, null, Declared(error), (short)action, true), ct);
    }

    private static string Declared(BksError error) => JsonSerializer.Serialize(new
    {
        type = error.Type.ToString(),
        code = error.Code,
        message = error.Message,
        source = error.Source,
        origin = error.Origin.ToString(),
    });

    private async Task<BksResult<int>> RunAsync(BksTransactionContext context, KeyWrite write, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(context);
        var connection = await session.GetAsync(ct).ConfigureAwait(false);
        if (!connection.IsSuccess)
        {
            return BksResult<int>.Failure(connection.Errors);
        }

        var parameters = new
        {
            tenant = context.TenantId, channel = context.Channel, key = context.IdempotencyKey, code = context.TransactionCode,
            action = write.Action, status = write.Status, transactionId = write.TransactionSeqLogId, rawData = write.RawData, error = write.Error,
            userId = context.UserId, deviceId = context.DeviceId, attemptOnly = write.AttemptOnly, closeUnlogged = write.CloseUnlogged,
        };
        try
        {
            var value = await PostgreSqlConnection.Of(connection.Value!).Npgsql.ExecuteScalarAsync<int?>(
                new CommandDefinition(Write, parameters, cancellationToken: ct)).ConfigureAwait(false);
            return BksResult<int>.Success(value ?? 0);
        }
        catch (Exception exception) when (PostgreSqlErrors.IsDriverFailure(exception))
        {
            return BksResult<int>.Failure(PostgreSqlErrors.Of(exception));
        }
    }

    private sealed record KeyWrite(
        short Status, long? TransactionSeqLogId, string? RawData, string? Error, short Action = Execute, bool AttemptOnly = false, bool CloseUnlogged = false);

    private sealed class KeyRow
    {
        public int Outcome { get; init; }

        public string? TransactionCode { get; init; }

        public long? TransactionSeqLogId { get; init; }

        public string? RawData { get; init; }

        public string? Error { get; init; }
    }
}
