using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;
using Dapper;
using Npgsql;
using NpgsqlTypes;

namespace Bks.Engine.Adapters.Outbound.Database.PostgreSql;

/// <summary>Um pool por conexão. A chave com o segredo fica só na memória do processo.</summary>
internal sealed class PostgreSqlDatabaseFactory : IEngineDatabaseFactory, IAsyncDisposable, IDisposable
{
    private readonly ConcurrentDictionary<string, Lazy<PostgreSqlDatabase>> databases = new(StringComparer.Ordinal);

    public IEngineDatabase For(BksSecret connectionString) => databases.GetOrAdd(
        connectionString.Reveal(),
        static text => new(() => new PostgreSqlDatabase(NpgsqlDataSource.Create(text)))).Value;

    public async ValueTask DisposeAsync()
    {
        foreach (var database in databases.Values)
        {
            await database.Value.DisposeAsync().ConfigureAwait(false);
        }
    }

    public void Dispose()
    {
        foreach (var database in databases.Values)
        {
            database.Value.Dispose();
        }
    }
}

internal sealed class PostgreSqlDatabase(NpgsqlDataSource source) : IEngineDatabase, IAsyncDisposable, IDisposable
{
    /// <summary>O limite de trava que a procedure põe vence antes do limite do comando.</summary>
    private const int RunTimeoutMarginSeconds = 5;

    private const string CatalogColumns = """
        SELECT code, tag, version, mode, contract, procedureName, inputLayout::text AS inputLayout, outputLayout::text AS outputLayout,
               requiresCode, timeoutSeconds, reverses
        FROM bks.transactionCatalog
        """;

    private const string CatalogSql = CatalogColumns + " WHERE code = @code AND isCurrent";

    private const string CatalogVersionSql = CatalogColumns + " WHERE code = @code AND version = @version";

    private const string PreparedSql = """
        SELECT authorizationCode, transactionCode, transactionTag, channel, idempotencyKey, userId, createdAt FROM bks.transactionLog
        WHERE tenantId = @tenantId AND status = 'Prepared'
        ORDER BY createdAt, authorizationCode LIMIT @limit
        """;

    private const string LogSql = """
        SELECT authorizationCode, transactionCode, transactionTag, version, status, channel, userId, idempotencyKey, context::text AS context,
               input::text AS input, completedInput::text AS completedInput, output::text AS output, error::text AS error, createdAt, finishedAt,
               decision, decidedBy, decidedAt, decisionContext::text AS decisionContext, decisionInput::text AS decisionInput,
               decisionOutput::text AS decisionOutput, reversesAuthorizationCode
        FROM bks.transactionLog
        WHERE tenantId = @tenantId
          AND (@code::bigint IS NULL OR authorizationCode = @code::bigint)
          AND (@key::text IS NULL OR (channel = @channel AND idempotencyKey = @key::text))
        """;

    public string Name { get; } = Guid.CreateVersion7().ToString();

    public Task<CatalogEntry?> ReadCatalogAsync(int code, CancellationToken ct) => ReadEntryAsync(CatalogSql, new { code }, ct);

    public Task<CatalogEntry?> ReadCatalogVersionAsync(int code, int version, CancellationToken ct) =>
        ReadEntryAsync(CatalogVersionSql, new { code, version }, ct);

    public Task<IReadOnlyList<BksPreparedEntry>> ListPreparedAsync(string tenantId, int limit, CancellationToken ct) => PostgreSqlFailures.GuardAsync(async () =>
    {
        var connection = await source.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            var rows = await connection.QueryAsync<BksPreparedEntry>(
                new CommandDefinition(PreparedSql, new { tenantId, limit }, cancellationToken: ct)).ConfigureAwait(false);
            return (IReadOnlyList<BksPreparedEntry>)[.. rows];
        }
    });

    public Task<BksProcedureReply> QueryAsync(ProcedureCall call, CancellationToken ct) => PostgreSqlFailures.GuardAsync(async () =>
    {
        var connection = await source.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            var batch = new NpgsqlBatch(connection) { Timeout = call.TimeoutSeconds };
            await using (batch.ConfigureAwait(false))
            {
                batch.BatchCommands.Add(new("BEGIN READ ONLY"));
                batch.BatchCommands.Add(PostgreSqlCommands.ToCommand(call));
                batch.BatchCommands.Add(new("COMMIT"));
                var reader = await batch.ExecuteReaderAsync(ct).ConfigureAwait(false);
                await using (reader.ConfigureAwait(false))
                {
                    return await reader.ReadReplyAsync(call, ct).ConfigureAwait(false);
                }
            }
        }
    }, call.ProcedureName);

    public Task<IEngineTransaction> BeginAsync(CancellationToken ct) => PostgreSqlFailures.GuardAsync<IEngineTransaction>(async () =>
    {
        var connection = await source.OpenConnectionAsync(ct).ConfigureAwait(false);
        try
        {
            return new PostgreSqlTransaction(connection, await connection.BeginTransactionAsync(ct).ConfigureAwait(false));
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    });

    /// <summary>Um comando sozinho: em lote, o Npgsql abriria uma transação implícita, e o COMMIT da procedure falharia nela.</summary>
    public Task<RunReply> RunAsync(RunCall call, CancellationToken ct) => PostgreSqlFailures.GuardAsync(async () =>
    {
        var connection = await source.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            return await PostgreSqlFailures.GuardRunAsync(async () =>
            {
                var command = new NpgsqlCommand($"CALL {call.ProcedureName}($1, $2, $3, NULL, NULL, NULL)", connection)
                {
                    CommandTimeout = call.TimeoutSeconds + RunTimeoutMarginSeconds,
                };
                await using (command.ConfigureAwait(false))
                {
                    command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Jsonb, Value = call.Header });
                    command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Jsonb, Value = call.Payload });
                    command.Parameters.Add(new NpgsqlParameter { NpgsqlDbType = NpgsqlDbType.Jsonb, Value = call.Request });
                    var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
                    await using (reader.ConfigureAwait(false))
                    {
                        return await reader.ReadAsync(ct).ConfigureAwait(false)
                            ? new RunReply(reader.Text(0), reader.Text(1), reader.Text(2))
                            : new RunReply(null, null, null);
                    }
                }
            }, call.ProcedureName).ConfigureAwait(false);
        }
    });

    public Task<BksLogEntry?> FindLogAsync(string tenantId, string channel, BksTransactionLocator target, CancellationToken ct) => PostgreSqlFailures.GuardAsync(async () =>
    {
        var connection = await source.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            return await connection.QuerySingleOrDefaultAsync<BksLogEntry>(
                new CommandDefinition(LogSql, new { tenantId, channel, code = target.AuthorizationCode, key = target.IdempotencyKey }, cancellationToken: ct)).ConfigureAwait(false);
        }
    });

    public ValueTask DisposeAsync() => source.DisposeAsync();

    public void Dispose() => source.Dispose();

    private Task<CatalogEntry?> ReadEntryAsync(string sql, object values, CancellationToken ct) => PostgreSqlFailures.GuardAsync(async () =>
    {
        var connection = await source.OpenConnectionAsync(ct).ConfigureAwait(false);
        await using (connection.ConfigureAwait(false))
        {
            var row = await connection.QuerySingleOrDefaultAsync<CatalogRow>(
                new CommandDefinition(sql, values, cancellationToken: ct)).ConfigureAwait(false);
            return row is null ? null : await ToEntryAsync(row, ct).ConfigureAwait(false);
        }
    });

    private static async Task<CatalogEntry> ToEntryAsync(CatalogRow row, CancellationToken ct)
    {
        try
        {
            return new(
                row.Code, row.Tag, row.Version, Enum.Parse<TransactionMode>(row.Mode), row.Contract, row.ProcedureName,
                await Layout.ReadAsync(row.InputLayout, ct).ConfigureAwait(false),
                await Layout.ReadAsync(row.OutputLayout, ct).ConfigureAwait(false),
                row.RequiresCode, row.TimeoutSeconds, row.Reverses);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new EngineDatabaseException(
                BksError.Engine(BksErrorCodes.LayoutUnreadable, "O layout da transação não pode ser lido."), exception);
        }
    }

    private sealed record CatalogRow(
        int Code, string Tag, int Version, string Mode, string Contract, string? ProcedureName,
        string InputLayout, string OutputLayout, bool RequiresCode, int TimeoutSeconds, int? Reverses);
}
