using System;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Contracts;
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

    /// <summary>A CALL que a procedure comita. Queda, cancelamento ou tempo esgotado depois do envio não dizem se o COMMIT aconteceu.</summary>
    public static async Task<T> GuardRunAsync<T>(Func<Task<T>> run, string procedureName)
    {
        try
        {
            return await run().ConfigureAwait(false);
        }
        catch (PostgresException exception) when (!IsUnknownOutcome(exception.SqlState))
        {
            throw new EngineDatabaseException(ToRunError(exception, procedureName), exception);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
        {
            var error = BksError.Engine(
                BksErrorCodes.OutcomeUnknown, "A conexão caiu ou o tempo se esgotou durante a chamada. Reenvie com a mesma chave.",
                source: Source(procedureName, exception as PostgresException), exception: exception);
            throw new EngineDatabaseException(error, exception);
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

    /// <summary>O erro que o banco devolveu desfez a transação inteira: a chave fica livre.</summary>
    private static BksError ToRunError(PostgresException exception, string procedureName) => exception.SqlState switch
    {
        "BKS07" or "BKS08" => BksError.Engine(
            BksErrorCodes.RefusalInvalid, "A recusa da procedure fere o contrato do template.", source: Source(procedureName, exception), exception: exception),
        "BKS09" => BksError.Engine(
            BksErrorCodes.ProcedureFailure, "A procedure não seguiu o template.", source: Source(procedureName, exception), exception: exception),
        "BKS10" => ProcedureRefusal.OutputInvalid(procedureName),
        "55P03" => BksError.Engine(BksErrorCodes.DatabaseTimeout, "A linha ficou travada além do tempo limite.", source: Source(procedureName, exception), exception: exception),
        _ => ToError(exception, procedureName),
    };

    private static bool IsUnknownOutcome(string sqlState) =>
        sqlState == "57014" || sqlState.StartsWith("57P", StringComparison.Ordinal) || sqlState.StartsWith("08", StringComparison.Ordinal);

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
