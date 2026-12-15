using System;
using Bks.Engine.Sessions.Results;
using Npgsql;

namespace Bks.Engine.Internal.Database.PostgreSql;

/// <summary>A exceção do driver como erro de infraestrutura; a mensagem do banco nunca sai.</summary>
internal static class PostgreSqlErrors
{
    private const string UndefinedFunction = "42883";
    private const string QueryCanceled = "57014";

    /// <summary>Verdadeiro para a exceção que o driver lança; o cancelamento do chamador propaga.</summary>
    public static bool IsDriverFailure(Exception exception) =>
        exception is NpgsqlException or TimeoutException
        || (exception is InvalidOperationException && exception.InnerException is NpgsqlException);

    /// <summary>O erro da exceção do driver; o nome da <c>spt</c> só entra no <c>50103</c>.</summary>
    public static BksError Of(Exception exception, string? sptName = null) => exception switch
    {
        PostgresException { SqlState: UndefinedFunction } => new(
            BksErrorType.Infrastructure, BksErrorOrigin.SqlRuntime, BksErrorCodes.SptNotFound, $"A spt {sptName} não existe no banco."),
        PostgresException { SqlState: QueryCanceled } => Timeout(BksErrorOrigin.SqlRuntime),
        PostgresException postgres => new(
            BksErrorType.Infrastructure, BksErrorOrigin.SqlRuntime, BksErrorCodes.DatabaseFailure, $"Falha do banco sem envelope, SQLSTATE {postgres.SqlState}."),
        _ when IsTimeout(exception) => Timeout(BksErrorOrigin.Network),
        _ => new(BksErrorType.Infrastructure, BksErrorOrigin.Network, BksErrorCodes.DatabaseFailure, "Falha de conexão com o banco."),
    };

    /// <summary>A conexão que não abre: sempre <c>50105</c>; o tempo esgotado na abertura é rede, não <c>spt</c>.</summary>
    public static BksError Unreachable(Exception exception) => exception is PostgresException postgres
        ? new(BksErrorType.Infrastructure, BksErrorOrigin.SqlRuntime, BksErrorCodes.DatabaseFailure, $"Falha do banco sem envelope, SQLSTATE {postgres.SqlState}.")
        : new(BksErrorType.Infrastructure, BksErrorOrigin.Network, BksErrorCodes.DatabaseFailure, "Falha de conexão com o banco.");

    /// <summary>O código sem linha ativa no catálogo.</summary>
    public static BksError CatalogEntryNotFound(string transactionCode) =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.CatalogEntryNotFound, $"A transação {transactionCode} não tem linha ativa no catálogo.");

    /// <summary>O <c>spt_name</c> do catálogo fora do formato <c>schema.nome</c>.</summary>
    public static BksError SptNameOutOfFormat(string transactionCode) =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.CatalogEntryUnreadable, $"O spt_name de {transactionCode} está fora do formato schema.nome.");

    private static bool IsTimeout(Exception exception) =>
        exception is TimeoutException || exception.InnerException is TimeoutException;

    private static BksError Timeout(BksErrorOrigin origin) =>
        new(BksErrorType.Infrastructure, origin, BksErrorCodes.SptTimeout, "O tempo limite da spt se esgotou.");
}
