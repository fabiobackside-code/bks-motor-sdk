using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Dapper;

namespace Bks.Engine.Internal.Database.PostgreSql;

/// <summary>Lê a linha ativa do código no catálogo, num comando só e sem cache.</summary>
internal sealed partial class PostgreSqlCatalogReader(ISessionConnection session) : ICatalogReader
{
    private const string ActiveRow = """
        SELECT transaction_code AS TransactionCode, version AS Version, spt_name AS SptName,
               input_schema::text AS InputSchema, output_schema::text AS OutputSchema,
               timeout_seconds AS TimeoutSeconds, writes_log AS WritesLog,
               uses_idempotency AS UsesIdempotency, rule_in_spt AS RuleInSpt
          FROM bks.transaction_catalog
         WHERE transaction_code = @code AND active
        """;

    public async Task<BksResult<CatalogEntry>> ReadAsync(string transactionCode, CancellationToken ct)
    {
        var connection = await session.GetAsync(ct);
        if (!connection.IsSuccess)
        {
            return BksResult<CatalogEntry>.Failure(connection.Errors);
        }

        var npgsql = ((PostgreSqlConnection)connection.Value!).Npgsql;
        CatalogEntry? row;
        try
        {
            row = await npgsql.QuerySingleOrDefaultAsync<CatalogEntry>(
                new CommandDefinition(ActiveRow, new { code = transactionCode }, cancellationToken: ct));
        }
        catch (Exception exception) when (PostgreSqlErrors.IsDriverFailure(exception))
        {
            return BksResult<CatalogEntry>.Failure(PostgreSqlErrors.Of(exception));
        }

        return row switch
        {
            null => BksResult<CatalogEntry>.Failure(new BksError(
                BksErrorType.Infrastructure, BksErrorOrigin.Engine, 50101, $"A transação {transactionCode} não tem linha ativa no catálogo.")),
            _ when !SptName().IsMatch(row.SptName) => BksResult<CatalogEntry>.Failure(new BksError(
                BksErrorType.Infrastructure, BksErrorOrigin.Engine, 50102, $"O spt_name de {transactionCode} está fora do formato schema.nome.")),
            _ => BksResult<CatalogEntry>.Success(row),
        };
    }

    [GeneratedRegex("^[a-z][a-z0-9_]*\\.[a-z][a-z0-9_]*$", RegexOptions.CultureInvariant)]
    private static partial Regex SptName();
}
