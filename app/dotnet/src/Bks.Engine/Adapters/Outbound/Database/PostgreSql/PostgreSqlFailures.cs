using System;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Npgsql;

namespace Bks.Engine.Adapters.Outbound.Database.PostgreSql;

/// <summary>Traduz a falha do driver. A origem leva o SQLSTATE e os nomes de tabela, coluna e restrição, nunca o texto da mensagem.</summary>
internal static class PostgreSqlFailures
{
    public static Task<T> GuardAsync<T>(Func<Task<T>> run) => GuardAsync(run, procedureName: null);

    /// <summary>Com <paramref name="procedureName"/>, o erro que não é de disponibilidade é da procedure.</summary>
    public static async Task<T> GuardAsync<T>(Func<Task<T>> run, string? procedureName)
    {
        try
        {
            return await run().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
        {
            throw new EngineDatabaseException(ToError(exception, procedureName), exception);
        }
    }

    public static BksError ToError(Exception exception, string? procedureName)
    {
        var postgres = exception as PostgresException ?? exception.InnerException as PostgresException;
        var source = Source(procedureName, postgres);
        if (postgres is null)
        {
            return exception is TimeoutException || exception.InnerException is TimeoutException
                ? BksError.Engine(BksErrorCodes.DatabaseTimeout, "O tempo limite se esgotou.", source: source, exception: exception)
                : BksError.Engine(BksErrorCodes.DatabaseFailure, "Falha de conexão com o banco.", source: source, exception: exception);
        }

        if (postgres.SqlState == "57014")
        {
            return BksError.Engine(BksErrorCodes.DatabaseTimeout, "O tempo limite se esgotou.", source: source, exception: exception);
        }

        if (IsAvailability(postgres.SqlState))
        {
            return BksError.Engine(BksErrorCodes.DatabaseFailure, $"O banco está indisponível, SQLSTATE {postgres.SqlState}.", source: source, exception: exception);
        }

        return procedureName is null
            ? BksError.Engine(BksErrorCodes.DatabaseError, $"O banco recusou um comando do motor, SQLSTATE {postgres.SqlState}.", source: source, exception: exception)
            : BksError.Engine(BksErrorCodes.ProcedureFailure, $"A procedure falhou, SQLSTATE {postgres.SqlState}.", source: source, exception: exception);
    }

    private static bool IsAvailability(string sqlState) =>
        sqlState.StartsWith("08", StringComparison.Ordinal) || sqlState.StartsWith("53", StringComparison.Ordinal)
        || sqlState.StartsWith("57", StringComparison.Ordinal) || sqlState.StartsWith("58", StringComparison.Ordinal);

    private static string Source(string? procedureName, PostgresException? postgres)
    {
        var origin = procedureName ?? BksError.EngineSource;
        if (postgres is null)
        {
            return origin;
        }

        var parts = new[] { ("tabela", postgres.TableName), ("coluna", postgres.ColumnName), ("restrição", postgres.ConstraintName) }
            .Where(static part => !string.IsNullOrEmpty(part.Item2))
            .Select(static part => $"{part.Item1} {part.Item2}");
        return string.Join(", ", [$"{origin}: SQLSTATE {postgres.SqlState}", .. parts]);
    }
}
