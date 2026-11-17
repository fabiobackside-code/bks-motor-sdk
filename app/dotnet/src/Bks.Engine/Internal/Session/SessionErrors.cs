using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Session;

/// <summary>Erros da abertura da sessão: um código por capacidade.</summary>
internal static class SessionErrors
{
    public static BksError InvalidHeader() =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, 40001, "Cabeçalho da sessão inválido: DeviceId é obrigatório.");

    public static BksError IdentityRefused() =>
        new(BksErrorType.Security, BksErrorOrigin.Engine, 70001, "Identidade recusada.");

    public static BksError ConnectionStringUnavailable() =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, 52001, "String de conexão indisponível na porta de segredo.");

    public static BksError ConnectionStringRefused() =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, 52002, "String de conexão recusada pela política do banco.");

    public static BksError ReferenceDateUnavailable() =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, 52003, "Data de referência indisponível.");

    public static BksError Unexpected() =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, 50001, "Falha inesperada na abertura da sessão.");

    public static BksError Reportable(BksEngineOptions options) =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, options.DefaultFailureCode, options.DefaultFailureMessage);
}
