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
}
