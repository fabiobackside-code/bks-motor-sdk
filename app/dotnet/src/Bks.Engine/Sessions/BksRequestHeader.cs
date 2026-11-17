using System.Collections.Generic;

namespace Bks.Engine.Sessions;

/// <summary>O que o host entrega para abrir a sessão.</summary>
public readonly record struct BksRequestHeader
{
    /// <summary>Cria o cabeçalho sem validar: a validação volta como resultado, não como exceção.</summary>
    public BksRequestHeader(
        string deviceId,
        string? channel,
        string? userId,
        string? approverId,
        string? credential,
        IReadOnlyDictionary<string, string>? headers)
    {
        DeviceId = deviceId;
        Channel = channel;
        UserId = userId;
        ApproverId = approverId;
        Credential = credential;
        Headers = headers;
    }

    /// <summary>Dispositivo de origem; obrigatório.</summary>
    public string DeviceId { get; init; }

    /// <summary>Canal da chamada.</summary>
    public string? Channel { get; init; }

    /// <summary>Usuário que o host já resolveu.</summary>
    public string? UserId { get; init; }

    /// <summary>Aprovador, quando a chamada tem um.</summary>
    public string? ApproverId { get; init; }

    /// <summary>Credencial para um resolver de identidade do consumidor.</summary>
    public string? Credential { get; init; }

    /// <summary>Cabeçalhos extras para um resolver de identidade do consumidor.</summary>
    public IReadOnlyDictionary<string, string>? Headers { get; init; }
}
