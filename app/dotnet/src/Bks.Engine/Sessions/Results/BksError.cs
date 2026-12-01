using System.IO;
using System.Runtime.CompilerServices;

namespace Bks.Engine.Sessions.Results;

/// <summary>Erro com natureza, origem, código, mensagem e fonte.</summary>
public sealed record BksError
{
    /// <summary>Cria o erro; a fonte vem do membro e do arquivo de quem o cria.</summary>
    public BksError(
        BksErrorType type,
        BksErrorOrigin origin,
        int code,
        string message,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "")
    {
        Type = type;
        Origin = origin;
        Code = code;
        Message = message;
        Source = $"{Path.GetFileNameWithoutExtension(file)}.{member}";
    }

    /// <summary>O erro com a fonte que quem o declarou informou; sem ela, a fonte é a de quem chama.</summary>
    internal static BksError Declared(
        BksErrorType type,
        BksErrorOrigin origin,
        int code,
        string message,
        string? source,
        [CallerMemberName] string member = "",
        [CallerFilePath] string file = "")
    {
        var error = new BksError(type, origin, code, message, member, file);
        return string.IsNullOrWhiteSpace(source) ? error : error with { Source = source };
    }

    /// <summary>Natureza do erro.</summary>
    public BksErrorType Type { get; }

    /// <summary>Origem do erro.</summary>
    public BksErrorOrigin Origin { get; }

    /// <summary>Código do erro.</summary>
    public int Code { get; }

    /// <summary>Mensagem do erro, sem valor sensível.</summary>
    public string Message { get; }

    /// <summary>Tipo e membro que criaram o erro; vai ao span, nunca ao cliente.</summary>
    public string Source { get; private init; }
}
