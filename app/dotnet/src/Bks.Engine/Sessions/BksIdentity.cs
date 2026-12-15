using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Bks.Engine.Sessions;

/// <summary>Identidade resolvida na abertura da sessão.</summary>
public sealed record BksIdentity
{
    /// <summary>Cria a identidade; <see cref="Subject"/> e <see cref="TenantId"/> são obrigatórios.</summary>
    public BksIdentity()
    {
    }

    /// <summary>Quem age na sessão; é o usuário da sessão.</summary>
    public required string Subject { get; init; }

    /// <summary>Tenant da identidade; tem de ser o das options.</summary>
    public required string TenantId { get; init; }

    /// <summary>Canal da chamada.</summary>
    public string? Channel { get; init; }

    /// <summary>Aprovador, quando a chamada tem um.</summary>
    public string? ApproverId { get; init; }

    /// <summary>Papéis da identidade.</summary>
    public IReadOnlyList<string> Roles { get; init; } = [];

    /// <summary>Escopos da identidade.</summary>
    public IReadOnlyList<string> Scopes { get; init; } = [];

    /// <summary>Demais atributos da identidade.</summary>
    public IReadOnlyDictionary<string, string> Claims { get; init; } = ReadOnlyDictionary<string, string>.Empty;
}
