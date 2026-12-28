namespace Bks.Engine;

/// <summary>Natureza do erro, para a aplicação escolher a resposta.</summary>
public enum BksErrorKind
{
    /// <summary>Entrada fora do layout ou chamada malformada.</summary>
    Input,

    /// <summary>Tenant, identidade ou autorização recusados.</summary>
    Access,

    /// <summary>Recusa de negócio, devolvida pela procedure e gravada no log.</summary>
    Business,

    /// <summary>A chave de idempotência já pertence a outro pedido.</summary>
    Conflict,

    /// <summary>Falha técnica; nada foi gravado, salvo em <see cref="BksErrorCodes.OutcomeUnknown"/>.</summary>
    Infrastructure,
}

/// <summary>Um erro: código estável, mensagem sem dado do usuário e, na entrada, o campo.</summary>
public sealed record BksError(BksErrorKind Kind, string Code, string Message, string? Field = null);
