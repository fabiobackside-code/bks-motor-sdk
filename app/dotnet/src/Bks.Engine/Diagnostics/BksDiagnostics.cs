namespace Bks.Engine.Diagnostics;

/// <summary>A fonte de spans e o medidor do motor, e os nomes que eles publicam.</summary>
public static class BksDiagnostics
{
    /// <summary>Nome do <c>ActivitySource</c> do motor.</summary>
    public const string SourceName = "Bks.Engine";

    /// <summary>Nome do <c>Meter</c> do motor.</summary>
    public const string MeterName = "Bks.Engine";

    /// <summary>Span da abertura da sessão inteira.</summary>
    public const string SessionOpenSpanName = "bks.session.open";

    /// <summary>Span filho da ida à porta de segredo.</summary>
    public const string SessionSecretSpanName = "bks.session.secret";

    /// <summary>Histograma da duração de cada operação pública da sessão, em segundos.</summary>
    public const string TransactionDurationName = "bks.transaction.duration";

    /// <summary>Histograma da duração de cada chamada à <c>spt</c>, em segundos.</summary>
    public const string DbClientOperationDurationName = "db.client.operation.duration";

    /// <summary>Contador do desfecho de cada consulta da chave de idempotência.</summary>
    public const string IdempotencyOutcomesName = "bks.idempotency.outcomes";

    /// <summary>Contador das falhas do cache de idempotência, sem atributo.</summary>
    public const string IdempotencyCacheFailuresName = "bks.idempotency.cache.failures";

    /// <summary>Contador dos estornos automáticos pela falha do pós crítico.</summary>
    public const string PostProcessingReversalsName = "bks.postprocessing.reversals";

    /// <summary>Valor de <see cref="TransactionCodeTag"/> na métrica quando o código não tem registro, para a métrica não crescer com código arbitrário.</summary>
    public const string TransactionCodeUnregistered = "unregistered";

    /// <summary>Operação pública medida: um dos oito valores <c>Operation*</c>.</summary>
    public const string OperationTag = "bks.operation";

    /// <summary><c>ExecuteAsync</c>.</summary>
    public const string OperationExecute = "execute";

    /// <summary><c>ExecutePendingAsync</c>.</summary>
    public const string OperationExecutePending = "execute_pending";

    /// <summary><c>EvaluateAsync</c>.</summary>
    public const string OperationEvaluate = "evaluate";

    /// <summary><c>ConfirmPendingAsync</c>.</summary>
    public const string OperationConfirm = "confirm";

    /// <summary><c>CancelPendingAsync</c>.</summary>
    public const string OperationCancel = "cancel";

    /// <summary><c>RecoverAsync</c> e <c>RecoverByKeyAsync</c>.</summary>
    public const string OperationRecover = "recover";

    /// <summary><c>CloseUnknownAsync</c>.</summary>
    public const string OperationClose = "close";

    /// <summary><c>ReverseAsync</c>.</summary>
    public const string OperationReverse = "reverse";

    /// <summary>Histograma da duração da abertura da sessão, em segundos.</summary>
    public const string SessionOpenDurationName = "bks.session.open.duration";

    /// <summary>Canal da chamada — categoria de origem, nunca a pessoa.</summary>
    public const string ChannelTag = "bks.channel";

    /// <summary>Desfecho da medição: <c>Success</c> ou <c>Failure</c>.</summary>
    public const string OutcomeTag = "bks.outcome";

    /// <summary>Natureza do erro, na falha.</summary>
    public const string ErrorTypeTag = "error.type";

    /// <summary>Evento do span, um por erro da falha.</summary>
    public const string ErrorEventName = "bks.error";

    /// <summary>Código do erro, no evento de erro.</summary>
    public const string ErrorCodeTag = "bks.error.code";

    /// <summary>Tipo e membro que criaram o erro, no evento de erro.</summary>
    public const string ErrorSourceTag = "bks.error.source";

    /// <summary>Motivo da recusa de identidade, sem valor sensível.</summary>
    public const string IdentityRefusalTag = "bks.identity.refusal";

    /// <summary>Span da execução de uma transação inteira.</summary>
    public const string TransactionExecuteSpanName = "bks.transaction.execute";

    /// <summary>Span da execução pela rota pendente.</summary>
    public const string TransactionExecutePendingSpanName = "bks.transaction.execute_pending";

    /// <summary>Span da avaliação, que não grava.</summary>
    public const string TransactionEvaluateSpanName = "bks.transaction.evaluate";

    /// <summary>Span da confirmação de uma pendente.</summary>
    public const string TransactionConfirmSpanName = "bks.transaction.confirm";

    /// <summary>Span do cancelamento de uma pendente.</summary>
    public const string TransactionCancelSpanName = "bks.transaction.cancel";

    /// <summary>Span da recuperação, pelo número ou pela chave.</summary>
    public const string TransactionRecoverSpanName = "bks.transaction.recover";

    /// <summary>Span do encerramento da execução desconhecida.</summary>
    public const string TransactionCloseSpanName = "bks.transaction.close";

    /// <summary>Span do estorno de uma transação confirmada.</summary>
    public const string TransactionReverseSpanName = "bks.transaction.reverse";

    /// <summary>Span da leitura do log da transação.</summary>
    public const string TransactionReadSpanName = "bks.transaction.read";

    /// <summary>Número sequencial único da transação, no span da operação que a acha ou gera.</summary>
    public const string TransactionIdTag = "bks.transaction.id";

    /// <summary>Código da transação, no span da operação.</summary>
    public const string TransactionCodeTag = "bks.transaction.code";

    /// <summary>Motivo da recusa de autorização, sem valor sensível.</summary>
    public const string AuthorizationRefusalTag = "bks.authorization.refusal";

    /// <summary>Tipo da exceção de uma falha inesperada; a mensagem não entra.</summary>
    public const string ExceptionTypeTag = "bks.exception.type";

    /// <summary>Span da etapa de validação da entrada, só no código com validação.</summary>
    public const string Step10SpanName = "step.10";

    /// <summary>Span da etapa de idempotência, só no código com idempotência.</summary>
    public const string Step20SpanName = "step.20";

    /// <summary>Span da etapa do executor.</summary>
    public const string Step40SpanName = "step.40";

    /// <summary>Span da etapa de pós-processamento, só no código com pós-processamento.</summary>
    public const string Step50SpanName = "step.50";

    /// <summary>Criticidade do pós-processamento, no span da etapa.</summary>
    public const string PostProcessingCriticalTag = "bks.postprocessing.critical";

    /// <summary>Evento do span da operação quando o motor desfaz a transação pela falha do pós crítico.</summary>
    public const string AutomaticReversalEventName = "bks.reversal.automatic";

    /// <summary>Span da leitura do catálogo.</summary>
    public const string CatalogResolveSpanName = "bks.catalog.resolve";

    /// <summary>Span da consulta e do registro da chave de idempotência.</summary>
    public const string IdempotencyCheckSpanName = "bks.idempotency.check";

    /// <summary>Prefixo do span de cada chamada de <c>spt</c>, a do <c>Cancel</c> inclusive; o nome é <c>CALL {spt}</c>.</summary>
    public const string SptSpanPrefix = "CALL ";

    /// <summary>Sistema de banco, no span da chamada de <c>spt</c>.</summary>
    public const string DbSystemNameTag = "db.system.name";

    /// <summary>Operação de banco, no span da chamada de <c>spt</c>.</summary>
    public const string DbOperationNameTag = "db.operation.name";

    /// <summary>Nome da <c>spt</c> chamada.</summary>
    public const string DbStoredProcedureNameTag = "db.stored_procedure.name";

    /// <summary>Valor de <see cref="DbOperationNameTag"/>.</summary>
    public const string DbOperationCall = "CALL";

    /// <summary>Chave de idempotência, no span da chave.</summary>
    public const string IdempotencyKeyTag = "bks.idempotency.key";

    /// <summary>Desfecho da consulta da chave, no span da chave: um dos quatro valores <c>IdempotencyOutcome*</c>.</summary>
    public const string IdempotencyOutcomeTag = "bks.idempotency.outcome";

    /// <summary>A chave nova foi registrada.</summary>
    public const string IdempotencyOutcomeRegistered = "registered";

    /// <summary>A resposta veio de uma chamada anterior, pelo banco ou pelo cache.</summary>
    public const string IdempotencyOutcomeReplayed = "replayed";

    /// <summary>A chave está em andamento.</summary>
    public const string IdempotencyOutcomeInProgress = "in_progress";

    /// <summary>A chave é de outro código.</summary>
    public const string IdempotencyOutcomeKeyConflict = "key_conflict";

    /// <summary>Resposta do cache de idempotência, no span da chave, só com cache registrado.</summary>
    public const string IdempotencyCacheOutcomeTag = "bks.idempotency.cache.outcome";

    /// <summary>Marca, no span da chave, a resposta que veio de uma chamada anterior.</summary>
    public const string IdempotencyReplayTag = "bks.idempotency.replay";

    /// <summary>O cache achou a chave.</summary>
    public const string IdempotencyCacheHit = "hit";

    /// <summary>O cache não tinha a chave.</summary>
    public const string IdempotencyCacheMiss = "miss";

    /// <summary>O cache falhou.</summary>
    public const string IdempotencyCacheFailed = "failed";

    /// <summary>Action da chamada da <c>spt</c>.</summary>
    public const string TransactionActionTag = "bks.transaction.action";
}
