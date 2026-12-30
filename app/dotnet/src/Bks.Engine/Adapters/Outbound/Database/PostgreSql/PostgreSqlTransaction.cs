using System;
using System.Data;
using System.Data.Common;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Contracts;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;
using Npgsql;
using NpgsqlTypes;

namespace Bks.Engine.Adapters.Outbound.Database.PostgreSql;

/// <summary>
/// Na gravação, 4 idas: registro (com o BEGIN), procedure, conclusão do log e commit. A decisão tem 5, com a leitura
/// do localizador antes da transação. A etapa em código soma a ida da conferência.
/// </summary>
internal sealed class PostgreSqlTransaction(NpgsqlConnection connection, NpgsqlTransaction transaction) : IEngineTransaction
{
    public DbConnection Connection => connection;

    public Task<Registration> RegisterAsync(
        CatalogEntry entry, BksTransactionContext context, string safeInput, string? safeCompletedInput, string? sensitiveDigest, CancellationToken ct) => PostgreSqlFailures.GuardAsync(async () =>
    {
        var batch = NewBatch(entry.TimeoutSeconds);
        await using (batch.ConfigureAwait(false))
        {
            batch.BatchCommands.Add(new NpgsqlBatchCommand("CALL bks.spxTransactionRegister($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, NULL, NULL, NULL, NULL)")
                .With(NpgsqlDbType.Text, context.TenantId)
                .With(NpgsqlDbType.Text, context.UserId)
                .With(NpgsqlDbType.Text, context.Channel)
                .With(NpgsqlDbType.Text, context.IdempotencyKey)
                .With(NpgsqlDbType.Integer, entry.Code)
                .With(NpgsqlDbType.Text, entry.Tag)
                .With(NpgsqlDbType.Integer, entry.Version)
                .With(NpgsqlDbType.Jsonb, ContextJson.ForLog(context))
                .With(NpgsqlDbType.Jsonb, safeInput)
                .With(NpgsqlDbType.Jsonb, safeCompletedInput)
                .With(NpgsqlDbType.Bigint, context.ReversesAuthorizationCode)
                .With(NpgsqlDbType.Text, sensitiveDigest));
            batch.BatchCommands.Add(new("SAVEPOINT bksProcess"));
            batch.BatchCommands.Add(new("SAVEPOINT bksOpen"));
            var reader = await batch.ExecuteReaderAsync(ct).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                await reader.ReadAsync(ct).ConfigureAwait(false);
                return new Registration(
                    Enum.Parse<RegistrationOutcome>(reader.GetString(0)),
                    reader.IsDBNull(1) ? 0 : reader.GetInt64(1),
                    reader.Text(2),
                    reader.Text(3));
            }
        }
    });

    public Task<BksProcedureReply> CallAsync(ProcedureCall call, CancellationToken ct) => PostgreSqlFailures.GuardAsync(async () =>
    {
        var batch = NewBatch(call.TimeoutSeconds);
        await using (batch.ConfigureAwait(false))
        {
            batch.BatchCommands.Add(PostgreSqlCommands.ToCommand(call));
            var reader = await batch.ExecuteReaderAsync(ct).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                return await reader.ReadReplyAsync(call, ct).ConfigureAwait(false);
            }
        }
    }, call.ProcedureName);

    public Task<T> GuardAsync<T>(Func<Task<T>> run) => PostgreSqlFailures.GuardAsync(run);

    /// <summary>Quem responde é o banco: o savepoint some com a transação, mesmo que outra tenha sido aberta depois.</summary>
    public Task<bool> IsOpenAsync(Exception? cause, CancellationToken ct) => PostgreSqlFailures.GuardAsync(async () =>
    {
        ThrowIfDisconnected(cause);
        try
        {
            var batch = NewBatch(timeoutSeconds: 30);
            await using (batch.ConfigureAwait(false))
            {
                batch.BatchCommands.Add(new("RELEASE SAVEPOINT bksOpen"));
                await batch.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
                return true;
            }
        }
        catch (PostgresException exception) when (exception.SqlState is "25P01" or "3B001" or "25P02")
        {
            return exception.SqlState == "25P02";
        }
        catch (Exception exception) when (exception is InvalidOperationException or EngineDatabaseException)
        {
            ThrowIfDisconnected(cause ?? exception);
            return false;
        }
    });

    public Task FinishAsync(string tenantId, long authorizationCode, string? safeOutput, string? refusal, bool prepare, CancellationToken ct) => PostgreSqlFailures.GuardAsync(async () =>
    {
        var batch = NewBatch(timeoutSeconds: 30);
        await using (batch.ConfigureAwait(false))
        {
            if (refusal is not null)
            {
                batch.BatchCommands.Add(new("ROLLBACK TO SAVEPOINT bksProcess"));
            }

            batch.BatchCommands.Add(new NpgsqlBatchCommand("CALL bks.spxTransactionFinish($1, $2, $3, $4, $5)")
                .With(NpgsqlDbType.Text, tenantId)
                .With(NpgsqlDbType.Bigint, authorizationCode)
                .With(NpgsqlDbType.Jsonb, safeOutput)
                .With(NpgsqlDbType.Jsonb, refusal)
                .With(NpgsqlDbType.Boolean, prepare));
            return await batch.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
    });

    public Task<Locked> LockAsync(BksTransactionContext context, DecisionInput input, int timeoutSeconds, CancellationToken ct) => PostgreSqlFailures.GuardAsync(async () =>
    {
        var batch = NewBatch(timeoutSeconds);
        await using (batch.ConfigureAwait(false))
        {
            batch.BatchCommands.Add(new NpgsqlBatchCommand("CALL bks.spxTransactionDecide($1, $2, $3, $4, $5, NULL, NULL, NULL, NULL)")
                .With(NpgsqlDbType.Text, context.TenantId)
                .With(NpgsqlDbType.Bigint, context.AuthorizationCode!.Value)
                .With(NpgsqlDbType.Text, context.UserId)
                .With(NpgsqlDbType.Jsonb, input.Safe)
                .With(NpgsqlDbType.Text, input.SensitiveDigest));
            batch.BatchCommands.Add(new("SAVEPOINT bksOpen"));
            var reader = await batch.ExecuteReaderAsync(ct).ConfigureAwait(false);
            await using (reader.ConfigureAwait(false))
            {
                await reader.ReadAsync(ct).ConfigureAwait(false);
                return new Locked(reader.Text(0), reader.Text(1), !reader.IsDBNull(2) && reader.GetBoolean(2), reader.Text(3));
            }
        }
    });

    public Task ConcludeAsync(
        BksTransactionContext context, PreparedDecision decision, DecisionInput input, string? safeOutput, int timeoutSeconds, CancellationToken ct) => PostgreSqlFailures.GuardAsync(async () =>
    {
        var batch = NewBatch(timeoutSeconds);
        await using (batch.ConfigureAwait(false))
        {
            batch.BatchCommands.Add(new NpgsqlBatchCommand("CALL bks.spxTransactionConclude($1, $2, $3, $4, $5, $6, $7, $8)")
                .With(NpgsqlDbType.Text, context.TenantId)
                .With(NpgsqlDbType.Bigint, context.AuthorizationCode!.Value)
                .With(NpgsqlDbType.Text, decision.ToString())
                .With(NpgsqlDbType.Text, context.UserId)
                .With(NpgsqlDbType.Jsonb, ContextJson.ForLog(context))
                .With(NpgsqlDbType.Jsonb, input.Safe)
                .With(NpgsqlDbType.Jsonb, safeOutput)
                .With(NpgsqlDbType.Text, input.SensitiveDigest));
            return await batch.ExecuteNonQueryAsync(ct).ConfigureAwait(false);
        }
    });

    public async Task CommitAsync()
    {
        try
        {
            await transaction.CommitAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch (PostgresException exception) when (!exception.SqlState.StartsWith("57P", StringComparison.Ordinal))
        {
            throw new EngineDatabaseException(PostgreSqlFailures.ToError(exception, procedureName: null), exception);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
        {
            throw new EngineDatabaseException(
                BksError.Engine(BksErrorCodes.OutcomeUnknown, "A conexão caiu no commit. Reenvie com a mesma chave.", exception: exception), exception);
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await transaction.DisposeAsync().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException or InvalidOperationException)
        {
            System.Diagnostics.Activity.Current?.AddEvent(new("bks.rollback.failed"));
        }
        finally
        {
            await connection.DisposeAsync().ConfigureAwait(false);
        }
    }

    /// <summary>Sem conexão não se sabe se a etapa encerrou nada: sai o erro de Infraestrutura, o da causa se ela for um.</summary>
    private void ThrowIfDisconnected(Exception? cause)
    {
        if (connection.State == ConnectionState.Open)
        {
            return;
        }

        if (cause is EngineDatabaseException { Error.Kind: BksErrorKind.Infrastructure } original)
        {
            ExceptionDispatchInfo.Throw(original);
        }

        var error = BksError.Engine(BksErrorCodes.DatabaseFailure, "A conexão com o banco caiu durante a etapa.", exception: cause);
        throw new EngineDatabaseException(error, cause ?? new InvalidOperationException(error.Description));
    }

    /// <summary>A etapa que engole o erro do próprio commit deixa a transação encerrada: nada mais roda nela.</summary>
    private NpgsqlBatch NewBatch(int timeoutSeconds)
    {
        try
        {
            return new(connection, transaction) { Timeout = timeoutSeconds };
        }
        catch (InvalidOperationException exception)
        {
            throw new EngineDatabaseException(
                BksError.Engine(BksErrorCodes.TransactionEnded, "A transação de banco foi encerrada antes da conclusão.", exception: exception), exception);
        }
    }
}
