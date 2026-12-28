using System;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Npgsql;

namespace Bks.Engine.Adapters.Outbound.Database.PostgreSql;

/// <summary>Traduz a falha do driver. A mensagem do banco nunca sai; o cancelamento do chamador propaga.</summary>
internal static class PostgreSqlFailures
{
    public static async Task<T> GuardAsync<T>(Func<Task<T>> run)
    {
        try
        {
            return await run().ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException)
        {
            throw new EngineDatabaseException(ToError(exception), exception);
        }
    }

    private static BksError ToError(Exception exception) => exception switch
    {
        PostgresException postgres => new(BksErrorKind.Infrastructure, BksErrorCodes.DatabaseFailure, $"Falha do banco, SQLSTATE {postgres.SqlState}."),
        _ when exception is TimeoutException || exception.InnerException is TimeoutException =>
            new(BksErrorKind.Infrastructure, BksErrorCodes.DatabaseTimeout, "O tempo limite do banco se esgotou."),
        _ => new(BksErrorKind.Infrastructure, BksErrorCodes.DatabaseFailure, "Falha de conexão com o banco."),
    };
}
