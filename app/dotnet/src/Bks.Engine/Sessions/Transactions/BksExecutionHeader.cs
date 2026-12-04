namespace Bks.Engine.Sessions.Transactions;

/// <summary>O cabeçalho com que a execução correu, sem credencial.</summary>
public sealed record BksExecutionHeader
{
    /// <summary>Cria o cabeçalho; o motor preenche cada campo.</summary>
    public BksExecutionHeader()
    {
    }

    /// <summary>O usuário que executou.</summary>
    public required string UserId { get; init; }

    /// <summary>O dispositivo da execução.</summary>
    public required string DeviceId { get; init; }

    /// <summary>O aprovador; nulo quando não há ou quando o cabeçalho vem da chave.</summary>
    public string? ApproverId { get; init; }

    /// <summary>O canal da execução.</summary>
    public string? Channel { get; init; }

    /// <summary>A chave de idempotência da execução.</summary>
    public string? IdempotencyKey { get; init; }
}
