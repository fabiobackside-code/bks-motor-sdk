using System.Collections.Generic;

namespace Bks.Engine.Tests.Architecture.Documents;

/// <summary>An approved package of a project; <c>Version</c> is null while still "a fixar".</summary>
internal sealed record PackageEntry(string Project, string Name, string? Version);

/// <summary>A folder role and the namespace prefixes its files may reference.</summary>
internal sealed record FolderRole(string Name, IReadOnlyList<string> Folders, IReadOnlyList<string> AllowedPrefixes);

/// <summary>A namespace confined to the listed folders; an empty list means no folder at all.</summary>
internal sealed record NamespaceConfinement(string Namespace, IReadOnlyList<string> AllowedFolders);

/// <summary>The parsed content of <c>PACOTES.md</c>.</summary>
internal sealed record PackagesDocument(
    IReadOnlyList<PackageEntry> Packages,
    IReadOnlyList<string> ForbiddenPackages,
    IReadOnlyList<FolderRole> Roles,
    IReadOnlyList<NamespaceConfinement> TransportBoundary,
    IReadOnlyList<NamespaceConfinement> NamedExceptions);

/// <summary>Delivery state of a vocabulary entry.</summary>
internal enum VocabularyState
{
    Planned,
    Delivered,
}

/// <summary>One public type of the vocabulary.</summary>
internal sealed record VocabularyEntry(string Role, string Type, string Namespace, VocabularyState State);

/// <summary>The parsed content of <c>VOCABULARIO.md</c>.</summary>
internal sealed record VocabularyDocument(IReadOnlyList<VocabularyEntry> Entries);
