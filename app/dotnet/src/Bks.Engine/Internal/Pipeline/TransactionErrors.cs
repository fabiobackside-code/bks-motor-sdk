using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>Erros da execução da transação: um código por capacidade.</summary>
internal static class TransactionErrors
{
    public static BksError NotRegistered(string code) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, 40002, $"A transação {code} não está registrada.");

    public static BksError TypesMismatch(string code) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, 40003, $"A entrada ou a saída pedidas não são as do registro de {code}.");

    public static BksError KeyRequired(string code) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, 40007, $"A transação {code} exige a chave de idempotência.");

    public static BksError ConcurrentUse() =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, 40009, "A sessão já tem uma execução em curso.");

    public static BksError Unexpected() =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, 50002, "Falha inesperada na execução da transação.");

    public static BksError NotAuthorized() =>
        new(BksErrorType.Security, BksErrorOrigin.Engine, 70002, "Autorização negada.");
}
