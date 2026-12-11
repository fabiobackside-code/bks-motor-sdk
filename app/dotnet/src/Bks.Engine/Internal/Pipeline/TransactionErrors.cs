using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>Erros da execução da transação: um código por capacidade.</summary>
internal static class TransactionErrors
{
    public static BksError NotRegistered(string code) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.TransactionNotRegistered, $"A transação {code} não está registrada.");

    public static BksError TypesMismatch(string code) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.TransactionTypesMismatch, $"A entrada ou a saída pedidas não são as do registro de {code}.");

    public static BksError KeyRequired(string code) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.IdempotencyKeyRequired, $"A transação {code} exige a chave de idempotência.");

    public static BksError KeyAlreadyUsed(string code) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.IdempotencyKeyAlreadyRegistered, $"A chave de idempotência de {code} já foi registrada.");

    public static BksError OperationRequiresLog(string code) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.OperationRequiresLog, $"A operação exige log, e a transação {code} não grava log.");

    public static BksError ExecutionClosed() =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, BksErrorCodes.ExecutionClosed, "execução encerrada sem gravação");

    public static BksError CloseHeaderMismatch(string field) =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, BksErrorCodes.DecisionHeaderMismatch, $"O cabeçalho do encerramento difere do da chave: {field}.");

    public static BksError CloseRequiresUnknownExecution(BksStatus status) =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, BksErrorCodes.CloseRequiresUnknownExecution, $"Só a execução desconhecida se encerra, e o estado é {status}.");

    public static BksError TransactionNotFound(string identifier) =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, BksErrorCodes.TransactionNotFound, $"não há transação {identifier} com esse código");

    public static BksError ExecutionInProgress(string code) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.ExecutionInProgress, $"A chamada de {code} com esta chave ainda está em execução.");

    public static BksError CriticalCacheFailed() =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.CriticalIdempotencyCacheFailed, "O cache de idempotência crítico não respondeu.");

    public static BksError ReplyOutOfContract(string reason) =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.SptReplyOutOfContract, $"O retorno da spt está fora do contrato: {reason}.");

    public static BksError TransitionWithoutCall(BksAction action) =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.TransitionWithoutSptCall, $"A ação {action} devolveu sucesso sem chamar a spt.");

    public static BksError SecondCall(BksAction action) =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.SecondSptCall, $"A ação {action} chamou a spt uma segunda vez.");

    public static BksError PendingDecisionNotAllowed() =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.PendingDecisionNotAllowed, "A pendente só é decidida pelo pós-processamento crítico, com o executor em sucesso, e uma vez.");

    public static BksError CriticalPostProcessingFailed() =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.CriticalPostProcessingFailed, "o pós-processamento crítico falhou e a transação foi desfeita");

    public static BksError CompensationFailed() =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.CompensationFailed, "A compensação falhou.");

    public static BksError CallCancelled() =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.CallCancelledBeforeConfirm, "A chamada foi cancelada entre o Execute e o Confirm.");

    public static BksError ConcurrentUse() =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.ConcurrentSessionUse, "A sessão já tem uma execução em curso.");

    public static BksError Unexpected() =>
        new(BksErrorType.Infrastructure, BksErrorOrigin.Engine, BksErrorCodes.UnexpectedExecutionFailure, "Falha inesperada na execução da transação.");

    public static BksError NoPending(long transactionSeqLogId) =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, BksErrorCodes.NoPendingTransaction, $"não há transação {transactionSeqLogId} pendente a decidir");

    public static BksError HeaderMismatch(long transactionSeqLogId, string field) =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, BksErrorCodes.DecisionHeaderMismatch, $"O cabeçalho da decisão difere do da transação {transactionSeqLogId}: {field}.");

    public static BksError ConfirmOfCancelled(long transactionSeqLogId) =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, BksErrorCodes.ConfirmOfCancelledTransaction, $"A transação {transactionSeqLogId} foi cancelada e não pode ser confirmada.");

    public static BksError CancelOfReversed(long transactionSeqLogId, long? reversal) =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, BksErrorCodes.CancelOfReversedTransaction, $"A transação {transactionSeqLogId} foi estornada pela transação {reversal}.");

    public static BksError RehydrationNull(string code) =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, BksErrorCodes.RehydrationReturnedNull, $"A reidratação de {code} devolveu nulo.");

    public static BksError CancelledByDecision() =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, BksErrorCodes.CancelledByDecision, "cancelada por decisão");

    public static BksError NotExecuted() =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, BksErrorCodes.TransactionNotCompleted, "A transação não foi executada.");

    public static BksError ReversalRouteMismatch(string code) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.ReversalRouteMismatch, $"O código {code} só roda pelo ReverseAsync, e o ReverseAsync só roda código de estorno.");

    public static BksError ReversalOfOtherCode(string code, string linked) =>
        new(BksErrorType.Contract, BksErrorOrigin.Engine, BksErrorCodes.ReversalOfOtherCode, $"O estorno {code} desfaz {linked}, e a original informada é de outro código.");

    public static BksError ReversalOriginal(int code, long transactionSeqLogId) =>
        new(BksErrorType.Business, BksErrorOrigin.Engine, code, code switch
        {
            BksErrorCodes.ReversalOriginalNotFound => $"não há transação {transactionSeqLogId} com esse código a estornar",
            BksErrorCodes.ReversalOriginalIsReversal => $"A transação {transactionSeqLogId} é um estorno e não se estorna.",
            BksErrorCodes.ReversalOriginalNotConfirmed => $"A transação {transactionSeqLogId} não está confirmada.",
            _ => $"A transação {transactionSeqLogId} já foi estornada.",
        });

    public static BksError NotAuthorized() =>
        new(BksErrorType.Security, BksErrorOrigin.Engine, BksErrorCodes.NotAuthorized, "Autorização negada.");
}
