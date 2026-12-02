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

    /// <summary>Código da transação, no span da execução.</summary>
    public const string TransactionCodeTag = "bks.transaction.code";

    /// <summary>Motivo da recusa de autorização, sem valor sensível.</summary>
    public const string AuthorizationRefusalTag = "bks.authorization.refusal";

    /// <summary>Tipo da exceção de uma falha inesperada; a mensagem não entra.</summary>
    public const string ExceptionTypeTag = "bks.exception.type";

    /// <summary>Span da etapa de idempotência, só no código com idempotência.</summary>
    public const string Step20SpanName = "step.20";

    /// <summary>Span da etapa do executor.</summary>
    public const string Step40SpanName = "step.40";

    /// <summary>Span da leitura do catálogo.</summary>
    public const string CatalogResolveSpanName = "bks.catalog.resolve";

    /// <summary>Span da consulta e do registro da chave de idempotência.</summary>
    public const string IdempotencyCheckSpanName = "bks.idempotency.check";

    /// <summary>Span de cada chamada de <c>spt</c>, a do <c>Cancel</c> inclusive.</summary>
    public const string SptExecSpanName = "bks.spt.exec";

    /// <summary>Chave de idempotência, no span da chave.</summary>
    public const string IdempotencyKeyTag = "bks.idempotency.key";

    /// <summary>Desfecho que a consulta da chave achou, no span da chave.</summary>
    public const string IdempotencyOutcomeTag = "bks.idempotency.outcome";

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

    /// <summary>Nome da <c>spt</c> chamada.</summary>
    public const string ProcedureTag = "bks.procedure";

    /// <summary>Action da chamada da <c>spt</c>.</summary>
    public const string TransactionActionTag = "bks.transaction.action";
}
