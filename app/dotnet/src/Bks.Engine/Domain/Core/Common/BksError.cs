using System;

namespace Bks.Engine;

/// <summary>Natureza do erro, para a aplicação classificar a resposta.</summary>
public enum BksErrorKind
{
    /// <summary>O erro que o usuário entende e que tem relação direta com o negócio. Códigos de 60000 a 69999.</summary>
    Business,

    /// <summary>Os demais: entrada fora do layout, acesso, conflito, catálogo e defeito. Códigos de 40000 a 49999.</summary>
    System,

    /// <summary>Recurso indisponível ou falha dele: banco fora, conexão caída, tempo esgotado. Códigos de 50000 a 59999.</summary>
    Infrastructure,
}

/// <summary>Um erro: código numérico, tag estável, tipo e descrição; campo, origem e stack trace quando houver.</summary>
public sealed record BksError(
    int Code, string Tag, BksErrorKind Kind, string Description, string? Field = null, string? Source = null, string? StackTrace = null)
{
    /// <summary>O nome que o motor usa como origem dos erros dele.</summary>
    public const string EngineSource = "Bks.Engine";

    /// <summary>O número da transação já gravada, quando o erro vem depois do commit.</summary>
    public long? AuthorizationCode { get; init; }

    /// <summary>O tipo que a faixa do código indica; nulo fora das três faixas.</summary>
    public static BksErrorKind? KindOf(int code) => code switch
    {
        >= 40000 and <= 49999 => BksErrorKind.System,
        >= 50000 and <= 59999 => BksErrorKind.Infrastructure,
        >= 60000 and <= 69999 => BksErrorKind.Business,
        _ => null,
    };

    /// <summary>Um erro de negócio do consumidor, com código de 61000 a 69999.</summary>
    public static BksError Business(int code, string tag, string description, string? field = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(code, BksErrorCodes.ConsumerBusinessFirst);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(code, BksErrorCodes.ConsumerBusinessLast);
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        return new(code, tag, BksErrorKind.Business, description, field);
    }

    /// <summary>Um erro do motor, com a tag e o tipo da tabela de <see cref="BksErrorCodes"/>.</summary>
    internal static BksError Engine(int code, string description, string? field = null, string source = EngineSource, Exception? exception = null)
    {
        var (tag, kind) = BksErrorCodes.All[code];
        return new(code, tag, kind, description, field, source, exception?.StackTrace);
    }
}
