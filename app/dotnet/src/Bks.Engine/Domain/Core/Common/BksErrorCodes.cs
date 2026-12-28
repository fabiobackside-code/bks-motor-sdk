namespace Bks.Engine;

/// <summary>Os códigos de erro que o próprio motor emite.</summary>
public static class BksErrorCodes
{
    /// <summary>O corpo não é um objeto JSON.</summary>
    public const string InputNotJson = "INPUT.NOTJSON";

    /// <summary>Campo obrigatório ausente.</summary>
    public const string InputRequired = "INPUT.REQUIRED";

    /// <summary>Campo que o layout não tem.</summary>
    public const string InputUnknownField = "INPUT.UNKNOWNFIELD";

    /// <summary>Texto acima do tamanho do layout.</summary>
    public const string InputTooLong = "INPUT.TOOLONG";

    /// <summary>Tipo diferente do layout.</summary>
    public const string InputWrongType = "INPUT.WRONGTYPE";

    /// <summary>Outra regra do layout não atendida.</summary>
    public const string InputInvalid = "INPUT.INVALID";

    /// <summary>Chave de idempotência vazia.</summary>
    public const string KeyRequired = "KEY.REQUIRED";

    /// <summary>A chave já foi usada em outro pedido.</summary>
    public const string KeyConflict = "KEY.CONFLICT";

    /// <summary>A identidade não é do tenant pedido.</summary>
    public const string IdentityMismatch = "ACCESS.IDENTITYMISMATCH";

    /// <summary>O usuário não pode chamar o código.</summary>
    public const string AccessDenied = "ACCESS.DENIED";

    /// <summary>O código não tem versão corrente no catálogo.</summary>
    public const string CodeNotFound = "CATALOG.CODENOTFOUND";

    /// <summary>O modo do catálogo não combina com a chamada.</summary>
    public const string ModeMismatch = "CATALOG.MODEMISMATCH";

    /// <summary>A linha do catálogo pede algo que esta versão do motor ou esta aplicação não oferece.</summary>
    public const string NotSupported = "CATALOG.NOTSUPPORTED";

    /// <summary>O layout do catálogo não pode ser lido.</summary>
    public const string LayoutUnreadable = "CATALOG.LAYOUTUNREADABLE";

    /// <summary>O catálogo mudou duas vezes durante a mesma chamada.</summary>
    public const string CatalogChanged = "CATALOG.CHANGED";

    /// <summary>Falha do banco ou da conexão.</summary>
    public const string DatabaseFailure = "DATABASE.FAILURE";

    /// <summary>Tempo limite esgotado.</summary>
    public const string DatabaseTimeout = "DATABASE.TIMEOUT";

    /// <summary>A conexão caiu durante o commit; reenvie com a mesma chave para saber o desfecho.</summary>
    public const string OutcomeUnknown = "DATABASE.OUTCOMEUNKNOWN";

    /// <summary>O localizador não acha transação neste tenant, ou o número e a chave são de transações diferentes.</summary>
    public const string TwoPhaseNotFound = "TWOPHASE.NOTFOUND";

    /// <summary>A transação não é uma preparada: é de fase única, foi recusada ou é um estorno.</summary>
    public const string TwoPhaseNotPrepared = "TWOPHASE.NOTPREPARED";

    /// <summary>Desfazer a preparada já confirmada; o caminho é o estorno.</summary>
    public const string TwoPhaseAlreadyConfirmed = "TWOPHASE.ALREADYCONFIRMED";

    /// <summary>Confirmar a preparada já desfeita.</summary>
    public const string TwoPhaseAlreadyUndone = "TWOPHASE.ALREADYUNDONE";

    /// <summary>A mesma decisão repetida com outra entrada.</summary>
    public const string TwoPhaseConflict = "TWOPHASE.CONFLICT";

    /// <summary>A original do estorno não existe neste tenant ou é de outro código.</summary>
    public const string ReversalOriginalNotFound = "REVERSAL.ORIGINALNOTFOUND";

    /// <summary>A original do estorno não está confirmada.</summary>
    public const string ReversalOriginalNotConfirmed = "REVERSAL.ORIGINALNOTCONFIRMED";

    /// <summary>A original já tem estorno em andamento ou concluído.</summary>
    public const string ReversalAlreadyReversed = "REVERSAL.ALREADYREVERSED";
}
