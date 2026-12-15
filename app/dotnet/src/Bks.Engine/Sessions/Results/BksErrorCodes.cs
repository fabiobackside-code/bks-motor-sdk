namespace Bks.Engine.Sessions.Results;

/// <summary>Os códigos de erro que o motor produz, pelo significado.</summary>
public static class BksErrorCodes
{
    /// <summary>Cabeçalho da sessão inválido.</summary>
    public const int InvalidSessionHeader = 40001;

    /// <summary>Transação sem registro no motor.</summary>
    public const int TransactionNotRegistered = 40002;

    /// <summary>Entrada ou saída pedidas diferentes das do registro.</summary>
    public const int TransactionTypesMismatch = 40003;

    /// <summary>Corpo da mensagem que não bate com o <c>input_schema</c>.</summary>
    public const int BodyTypeMismatch = 40004;

    /// <summary>Payload que viola o <c>input_schema</c>.</summary>
    public const int PayloadViolatesInputSchema = 40005;

    /// <summary>Duas actions transicionadoras na mesma máscara.</summary>
    public const int TwoTransitionsInMask = 40006;

    /// <summary>Transação que exige a chave de idempotência e não a recebeu.</summary>
    public const int IdempotencyKeyRequired = 40007;

    /// <summary>Chave de idempotência já registrada.</summary>
    public const int IdempotencyKeyAlreadyRegistered = 40008;

    /// <summary>Sessão com uma execução já em curso.</summary>
    public const int ConcurrentSessionUse = 40009;

    /// <summary>Chave de idempotência cuja chamada ainda está em execução; a aguardando decisão é reenviada.</summary>
    public const int ExecutionInProgress = 40010;

    /// <summary>Operação que depende do log num código que não grava log.</summary>
    public const int OperationRequiresLog = 40011;

    /// <summary>Estorno de uma transação de outro código que o declarado.</summary>
    public const int ReversalOfOtherCode = 40012;

    /// <summary>Estorno por um código que não está ligado ao código da original.</summary>
    public const int ReversalRouteMismatch = 40013;

    /// <summary>Decisão da pendente pelo pós-processamento fora do crítico pendente com sucesso, ou repetida.</summary>
    public const int PendingDecisionNotAllowed = 40014;

    /// <summary>Falha inesperada na abertura da sessão.</summary>
    public const int UnexpectedSessionFailure = 50001;

    /// <summary>Falha inesperada na execução da transação.</summary>
    public const int UnexpectedExecutionFailure = 50002;

    /// <summary>Transação sem linha ativa no catálogo.</summary>
    public const int CatalogEntryNotFound = 50101;

    /// <summary>Linha do catálogo que não se lê.</summary>
    public const int CatalogEntryUnreadable = 50102;

    /// <summary>A <c>spt</c> do catálogo não existe no banco.</summary>
    public const int SptNotFound = 50103;

    /// <summary>Tempo limite da <c>spt</c> esgotado; o desfecho fica em aberto.</summary>
    public const int SptTimeout = 50104;

    /// <summary>Falha do banco ou da conexão sem envelope.</summary>
    public const int DatabaseFailure = 50105;

    /// <summary>Retorno da <c>spt</c> fora do contrato.</summary>
    public const int SptReplyOutOfContract = 50106;

    /// <summary>Saída da <c>spt</c> que viola o <c>output_schema</c>.</summary>
    public const int OutputViolatesOutputSchema = 50107;

    /// <summary>Action transicionadora que devolveu sucesso sem chamar a <c>spt</c>.</summary>
    public const int TransitionWithoutSptCall = 50201;

    /// <summary>Action que chamou a <c>spt</c> uma segunda vez.</summary>
    public const int SecondSptCall = 50202;

    /// <summary>Chamada cancelada entre o <c>Execute</c> e o <c>Confirm</c>.</summary>
    public const int CallCancelledBeforeConfirm = 50203;

    /// <summary>Compensação que falhou.</summary>
    public const int CompensationFailed = 50204;

    /// <summary>Pós-processamento crítico que falhou; o motor tenta desfazer a transação, e o <c>50204</c> depois dele diz que o desfazer falhou.</summary>
    public const int CriticalPostProcessingFailed = 50205;

    /// <summary>Cache de idempotência declarado crítico que não respondeu.</summary>
    public const int CriticalIdempotencyCacheFailed = 50301;

    /// <summary>Falha inesperada dentro da <c>spt</c>.</summary>
    public const int SptUnexpectedFailure = 50500;

    /// <summary><c>spt</c> que grava, ligada a um código sem <c>writes_log</c>.</summary>
    public const int SptCalledWithoutLog = 50600;

    /// <summary>Segredo indisponível na porta de segredo.</summary>
    public const int SecretUnavailable = 52001;

    /// <summary>String de conexão recusada pela política do banco.</summary>
    public const int ConnectionStringRefused = 52002;

    /// <summary>Data de referência indisponível.</summary>
    public const int ReferenceDateUnavailable = 52003;

    /// <summary>Estorno cuja transação original não existe.</summary>
    public const int ReversalOriginalNotFound = 60600;

    /// <summary>Estorno cuja original já é um estorno.</summary>
    public const int ReversalOriginalIsReversal = 60601;

    /// <summary>Estorno cuja original não está confirmada.</summary>
    public const int ReversalOriginalNotConfirmed = 60602;

    /// <summary>Estorno cuja original já foi estornada.</summary>
    public const int ReversalOriginalAlreadyReversed = 60603;

    /// <summary>Estorno já confirmado.</summary>
    public const int ReversalAlreadyConfirmed = 60604;

    /// <summary>Decisão com cabeçalho diferente do da execução.</summary>
    public const int DecisionHeaderMismatch = 60700;

    /// <summary>Não há transação pendente a decidir com esse número e código.</summary>
    public const int NoPendingTransaction = 60701;

    /// <summary>Confirmação de transação cancelada.</summary>
    public const int ConfirmOfCancelledTransaction = 60702;

    /// <summary>Cancelamento de transação estornada.</summary>
    public const int CancelOfReversedTransaction = 60703;

    /// <summary>Reidratação do envelope que devolveu nulo.</summary>
    public const int RehydrationReturnedNull = 60704;

    /// <summary>Causa do cancelamento pedido pela decisão.</summary>
    public const int CancelledByDecision = 60705;

    /// <summary>Não há transação com esse número e código para esse tenant.</summary>
    public const int TransactionNotFound = 60706;

    /// <summary>Encerramento de execução que não está com desfecho desconhecido.</summary>
    public const int CloseRequiresUnknownExecution = 60707;

    /// <summary>Execução já encerrada pelo consumidor.</summary>
    public const int ExecutionClosed = 60708;

    /// <summary>Transação não concluída: o erro reportável padrão de toda falha.</summary>
    public const int TransactionNotCompleted = 60999;

    /// <summary>Identidade recusada.</summary>
    public const int IdentityRefused = 70001;

    /// <summary>Autorização negada.</summary>
    public const int NotAuthorized = 70002;
}
