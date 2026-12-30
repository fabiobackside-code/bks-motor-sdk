using System.Collections.Generic;

namespace Bks.Engine;

/// <summary>Os erros que o próprio motor emite: o código numérico e a tag em texto estável de cada um.</summary>
public static class BksErrorCodes
{
    /// <summary>40101: O corpo não é um objeto JSON.</summary>
    public const int InputNotJson = 40101;

    /// <summary>A tag de <see cref="InputNotJson"/>.</summary>
    public const string InputNotJsonTag = "INPUT.NOTJSON";

    /// <summary>40102: Campo obrigatório ausente.</summary>
    public const int InputRequired = 40102;

    /// <summary>A tag de <see cref="InputRequired"/>.</summary>
    public const string InputRequiredTag = "INPUT.REQUIRED";

    /// <summary>40103: Campo que o layout não tem.</summary>
    public const int InputUnknownField = 40103;

    /// <summary>A tag de <see cref="InputUnknownField"/>.</summary>
    public const string InputUnknownFieldTag = "INPUT.UNKNOWNFIELD";

    /// <summary>40104: Texto acima do tamanho do layout.</summary>
    public const int InputTooLong = 40104;

    /// <summary>A tag de <see cref="InputTooLong"/>.</summary>
    public const string InputTooLongTag = "INPUT.TOOLONG";

    /// <summary>40105: Tipo diferente do layout.</summary>
    public const int InputWrongType = 40105;

    /// <summary>A tag de <see cref="InputWrongType"/>.</summary>
    public const string InputWrongTypeTag = "INPUT.WRONGTYPE";

    /// <summary>40106: Outra violação do layout.</summary>
    public const int InputInvalid = 40106;

    /// <summary>A tag de <see cref="InputInvalid"/>.</summary>
    public const string InputInvalidTag = "INPUT.INVALID";

    /// <summary>40201: Gravação sem chave de idempotência.</summary>
    public const int KeyRequired = 40201;

    /// <summary>A tag de <see cref="KeyRequired"/>.</summary>
    public const string KeyRequiredTag = "KEY.REQUIRED";

    /// <summary>40202: A chave já pertence a outro pedido, inclusive com outro valor no campo sensível.</summary>
    public const int KeyConflict = 40202;

    /// <summary>A tag de <see cref="KeyConflict"/>.</summary>
    public const string KeyConflictTag = "KEY.CONFLICT";

    /// <summary>40203: A chave de idempotência passa de 200 caracteres.</summary>
    public const int KeyTooLong = 40203;

    /// <summary>A tag de <see cref="KeyTooLong"/>.</summary>
    public const string KeyTooLongTag = "KEY.TOOLONG";

    /// <summary>40301: A identidade não pertence ao tenant pedido.</summary>
    public const int IdentityMismatch = 40301;

    /// <summary>A tag de <see cref="IdentityMismatch"/>.</summary>
    public const string IdentityMismatchTag = "ACCESS.IDENTITYMISMATCH";

    /// <summary>40302: O autorizador não libera o código.</summary>
    public const int AccessDenied = 40302;

    /// <summary>A tag de <see cref="AccessDenied"/>.</summary>
    public const string AccessDeniedTag = "ACCESS.DENIED";

    /// <summary>40401: O código não tem versão corrente no catálogo do tenant.</summary>
    public const int CodeNotFound = 40401;

    /// <summary>A tag de <see cref="CodeNotFound"/>.</summary>
    public const string CodeNotFoundTag = "CATALOG.CODENOTFOUND";

    /// <summary>40402: O modo da linha não bate com a chamada.</summary>
    public const int ModeMismatch = 40402;

    /// <summary>A tag de <see cref="ModeMismatch"/>.</summary>
    public const string ModeMismatchTag = "CATALOG.MODEMISMATCH";

    /// <summary>40403: A linha do catálogo e as etapas registradas não combinam.</summary>
    public const int NotSupported = 40403;

    /// <summary>A tag de <see cref="NotSupported"/>.</summary>
    public const string NotSupportedTag = "CATALOG.NOTSUPPORTED";

    /// <summary>40404: O layout gravado no catálogo não se lê.</summary>
    public const int LayoutUnreadable = 40404;

    /// <summary>A tag de <see cref="LayoutUnreadable"/>.</summary>
    public const string LayoutUnreadableTag = "CATALOG.LAYOUTUNREADABLE";

    /// <summary>40405: A versão do catálogo mudou durante a chamada.</summary>
    public const int CatalogChanged = 40405;

    /// <summary>A tag de <see cref="CatalogChanged"/>.</summary>
    public const string CatalogChangedTag = "CATALOG.CHANGED";

    /// <summary>40406: A linha tem campo sensível e o tenant não tem chave de HMAC.</summary>
    public const int SensitiveKeyMissing = 40406;

    /// <summary>A tag de <see cref="SensitiveKeyMissing"/>.</summary>
    public const string SensitiveKeyMissingTag = "CATALOG.SENSITIVEKEYMISSING";

    /// <summary>40407: A recusa da procedure fere o contrato.</summary>
    public const int RefusalInvalid = 40407;

    /// <summary>A tag de <see cref="RefusalInvalid"/>.</summary>
    public const string RefusalInvalidTag = "CATALOG.REFUSALINVALID";

    /// <summary>40408: A procedure falhou com erro do banco que não é de disponibilidade.</summary>
    public const int ProcedureFailure = 40408;

    /// <summary>A tag de <see cref="ProcedureFailure"/>.</summary>
    public const string ProcedureFailureTag = "PROCEDURE.FAILURE";

    /// <summary>40409: O banco recusou um comando do motor com erro que não é de disponibilidade.</summary>
    public const int DatabaseError = 40409;

    /// <summary>A tag de <see cref="DatabaseError"/>.</summary>
    public const string DatabaseErrorTag = "DATABASE.ERROR";

    /// <summary>40410: A saída da procedure ou da etapa em código não é um objeto JSON.</summary>
    public const int OutputInvalid = 40410;

    /// <summary>A tag de <see cref="OutputInvalid"/>.</summary>
    public const string OutputInvalidTag = "CATALOG.OUTPUTINVALID";

    /// <summary>40411: A etapa em código encerrou a transação do motor.</summary>
    public const int TransactionEnded = 40411;

    /// <summary>A tag de <see cref="TransactionEnded"/>.</summary>
    public const string TransactionEndedTag = "STEP.TRANSACTIONENDED";

    /// <summary>40412: A transação foi gravada, mas a saída não converte para o tipo pedido.</summary>
    public const int ResponseUnreadable = 40412;

    /// <summary>A tag de <see cref="ResponseUnreadable"/>.</summary>
    public const string ResponseUnreadableTag = "CATALOG.RESPONSEUNREADABLE";

    /// <summary>40413: A procedure voltou sem o estado que o template devolve em pState.</summary>
    public const int StateMissing = 40413;

    /// <summary>A tag de <see cref="StateMissing"/>.</summary>
    public const string StateMissingTag = "PROCEDURE.STATEMISSING";

    /// <summary>40501: O localizador não acha a transação no tenant.</summary>
    public const int TwoPhaseNotFound = 40501;

    /// <summary>A tag de <see cref="TwoPhaseNotFound"/>.</summary>
    public const string TwoPhaseNotFoundTag = "TWOPHASE.NOTFOUND";

    /// <summary>40502: A transação não é uma preparada.</summary>
    public const int TwoPhaseNotPrepared = 40502;

    /// <summary>A tag de <see cref="TwoPhaseNotPrepared"/>.</summary>
    public const string TwoPhaseNotPreparedTag = "TWOPHASE.NOTPREPARED";

    /// <summary>40503: Desfazer a confirmada.</summary>
    public const int TwoPhaseAlreadyConfirmed = 40503;

    /// <summary>A tag de <see cref="TwoPhaseAlreadyConfirmed"/>.</summary>
    public const string TwoPhaseAlreadyConfirmedTag = "TWOPHASE.ALREADYCONFIRMED";

    /// <summary>40504: Confirmar a desfeita.</summary>
    public const int TwoPhaseAlreadyUndone = 40504;

    /// <summary>A tag de <see cref="TwoPhaseAlreadyUndone"/>.</summary>
    public const string TwoPhaseAlreadyUndoneTag = "TWOPHASE.ALREADYUNDONE";

    /// <summary>40505: A decisão muda campo fixo ou repete com outra entrada.</summary>
    public const int TwoPhaseConflict = 40505;

    /// <summary>A tag de <see cref="TwoPhaseConflict"/>.</summary>
    public const string TwoPhaseConflictTag = "TWOPHASE.CONFLICT";

    /// <summary>40601: A original não existe no tenant ou é de outro código.</summary>
    public const int ReversalOriginalNotFound = 40601;

    /// <summary>A tag de <see cref="ReversalOriginalNotFound"/>.</summary>
    public const string ReversalOriginalNotFoundTag = "REVERSAL.ORIGINALNOTFOUND";

    /// <summary>40602: A original não está confirmada.</summary>
    public const int ReversalOriginalNotConfirmed = 40602;

    /// <summary>A tag de <see cref="ReversalOriginalNotConfirmed"/>.</summary>
    public const string ReversalOriginalNotConfirmedTag = "REVERSAL.ORIGINALNOTCONFIRMED";

    /// <summary>40603: A original já tem estorno.</summary>
    public const int ReversalAlreadyReversed = 40603;

    /// <summary>A tag de <see cref="ReversalAlreadyReversed"/>.</summary>
    public const string ReversalAlreadyReversedTag = "REVERSAL.ALREADYREVERSED";

    /// <summary>50101: Banco indisponível ou conexão recusada.</summary>
    public const int DatabaseFailure = 50101;

    /// <summary>A tag de <see cref="DatabaseFailure"/>.</summary>
    public const string DatabaseFailureTag = "DATABASE.FAILURE";

    /// <summary>50102: O tempo limite se esgotou.</summary>
    public const int DatabaseTimeout = 50102;

    /// <summary>A tag de <see cref="DatabaseTimeout"/>.</summary>
    public const string DatabaseTimeoutTag = "DATABASE.TIMEOUT";

    /// <summary>50103: A conexão caiu no commit; o reenvio com a mesma chave diz o desfecho.</summary>
    public const int OutcomeUnknown = 50103;

    /// <summary>A tag de <see cref="OutcomeUnknown"/>.</summary>
    public const string OutcomeUnknownTag = "DATABASE.OUTCOMEUNKNOWN";

    /// <summary>60001: Reservado ao motor; nenhum uso nesta versão.</summary>
    public const int BusinessRefused = 60001;

    /// <summary>A tag de <see cref="BusinessRefused"/>.</summary>
    public const string BusinessRefusedTag = "BUSINESS.REFUSED";

    /// <summary>A primeira faixa de código livre para a procedure e as etapas do consumidor.</summary>
    public const int ConsumerBusinessFirst = 61000;

    /// <summary>A última faixa de código livre para a procedure e as etapas do consumidor.</summary>
    public const int ConsumerBusinessLast = 69999;

    internal static IReadOnlyDictionary<int, (string Tag, BksErrorKind Kind)> All { get; } = new Dictionary<int, (string, BksErrorKind)>
    {
        [InputNotJson] = (InputNotJsonTag, BksErrorKind.System),
        [InputRequired] = (InputRequiredTag, BksErrorKind.System),
        [InputUnknownField] = (InputUnknownFieldTag, BksErrorKind.System),
        [InputTooLong] = (InputTooLongTag, BksErrorKind.System),
        [InputWrongType] = (InputWrongTypeTag, BksErrorKind.System),
        [InputInvalid] = (InputInvalidTag, BksErrorKind.System),
        [KeyRequired] = (KeyRequiredTag, BksErrorKind.System),
        [KeyConflict] = (KeyConflictTag, BksErrorKind.System),
        [KeyTooLong] = (KeyTooLongTag, BksErrorKind.System),
        [IdentityMismatch] = (IdentityMismatchTag, BksErrorKind.System),
        [AccessDenied] = (AccessDeniedTag, BksErrorKind.System),
        [CodeNotFound] = (CodeNotFoundTag, BksErrorKind.System),
        [ModeMismatch] = (ModeMismatchTag, BksErrorKind.System),
        [NotSupported] = (NotSupportedTag, BksErrorKind.System),
        [LayoutUnreadable] = (LayoutUnreadableTag, BksErrorKind.System),
        [CatalogChanged] = (CatalogChangedTag, BksErrorKind.System),
        [SensitiveKeyMissing] = (SensitiveKeyMissingTag, BksErrorKind.System),
        [RefusalInvalid] = (RefusalInvalidTag, BksErrorKind.System),
        [ProcedureFailure] = (ProcedureFailureTag, BksErrorKind.System),
        [DatabaseError] = (DatabaseErrorTag, BksErrorKind.System),
        [OutputInvalid] = (OutputInvalidTag, BksErrorKind.System),
        [TransactionEnded] = (TransactionEndedTag, BksErrorKind.System),
        [ResponseUnreadable] = (ResponseUnreadableTag, BksErrorKind.System),
        [StateMissing] = (StateMissingTag, BksErrorKind.System),
        [TwoPhaseNotFound] = (TwoPhaseNotFoundTag, BksErrorKind.System),
        [TwoPhaseNotPrepared] = (TwoPhaseNotPreparedTag, BksErrorKind.System),
        [TwoPhaseAlreadyConfirmed] = (TwoPhaseAlreadyConfirmedTag, BksErrorKind.System),
        [TwoPhaseAlreadyUndone] = (TwoPhaseAlreadyUndoneTag, BksErrorKind.System),
        [TwoPhaseConflict] = (TwoPhaseConflictTag, BksErrorKind.System),
        [ReversalOriginalNotFound] = (ReversalOriginalNotFoundTag, BksErrorKind.System),
        [ReversalOriginalNotConfirmed] = (ReversalOriginalNotConfirmedTag, BksErrorKind.System),
        [ReversalAlreadyReversed] = (ReversalAlreadyReversedTag, BksErrorKind.System),
        [DatabaseFailure] = (DatabaseFailureTag, BksErrorKind.Infrastructure),
        [DatabaseTimeout] = (DatabaseTimeoutTag, BksErrorKind.Infrastructure),
        [OutcomeUnknown] = (OutcomeUnknownTag, BksErrorKind.Infrastructure),
        [BusinessRefused] = (BusinessRefusedTag, BksErrorKind.Business),
    };
}
