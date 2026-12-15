using System.Collections.Generic;

namespace Bks.Engine.Tests.Architecture.Documents;

/// <summary>Um pacote aprovado de um projeto; <c>Version</c> é nulo enquanto está "a fixar".</summary>
internal sealed record PackageEntry(string Project, string Name, string? Version);

/// <summary>Um papel de pasta e os prefixos de namespace que os arquivos dela podem referenciar.</summary>
internal sealed record FolderRole(string Name, IReadOnlyList<string> Folders, IReadOnlyList<string> AllowedPrefixes);

/// <summary>Um namespace confinado às pastas listadas; lista vazia quer dizer nenhuma pasta.</summary>
internal sealed record NamespaceConfinement(string Namespace, IReadOnlyList<string> AllowedFolders);

/// <summary>O conteúdo lido do <c>PACOTES.md</c>.</summary>
internal sealed record PackagesDocument(
    IReadOnlyList<PackageEntry> Packages,
    IReadOnlyList<string> ForbiddenPackages,
    IReadOnlyList<FolderRole> Roles,
    IReadOnlyList<NamespaceConfinement> TransportBoundary,
    IReadOnlyList<NamespaceConfinement> NamedExceptions);

/// <summary>O estado de entrega de uma entrada do vocabulário.</summary>
internal enum VocabularyState
{
    Planned,
    Delivered,
}

/// <summary>Um tipo público do vocabulário.</summary>
internal sealed record VocabularyEntry(string Role, string Type, string Namespace, VocabularyState State);

/// <summary>O conteúdo lido do <c>VOCABULARIO.md</c>.</summary>
internal sealed record VocabularyDocument(IReadOnlyList<VocabularyEntry> Entries);
