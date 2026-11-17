using System.Collections.Generic;
using System.Linq;
using Bks.Engine.Tests.Architecture.Documents;
using Bks.Engine.Tests.Architecture.Sources;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Transport boundary guard: a confined namespace is referenced only from the folders it lists.</summary>
internal static class TransportBoundaryDetector
{
    /// <summary>The violations in <paramref name="files"/>; files outside <c>src/Bks.Engine/</c> are not inspected.</summary>
    public static IReadOnlyList<string> Inspect(
        IEnumerable<SourceFile> files,
        IReadOnlyList<NamespaceConfinement> confinements) =>
        files.SelectMany(file => InspectFile(file, confinements)).ToList();

    private static IEnumerable<string> InspectFile(SourceFile file, IReadOnlyList<NamespaceConfinement> confinements)
    {
        var enginePath = SourceTree.EngineRelative(file);
        if (enginePath is null)
        {
            return [];
        }

        return UsingDirectiveReader.Read(file.Content)
            .Select(directive => (Directive: directive, Confinement: MostSpecific(directive.Namespace, confinements)))
            .Where(item => item.Confinement is not null && !IsAllowedIn(enginePath, item.Confinement))
            .Select(item => $"{file.RelativePath}:{item.Directive.Line}: '{item.Directive.Namespace}' is confined to {Describe(item.Confinement!)}");
    }

    private static NamespaceConfinement? MostSpecific(string ns, IReadOnlyList<NamespaceConfinement> confinements) =>
        confinements
            .Where(confinement => UsingDirectiveReader.IsUnder(ns, confinement.Namespace))
            .OrderByDescending(confinement => confinement.Namespace.Length)
            .FirstOrDefault();

    private static bool IsAllowedIn(string enginePath, NamespaceConfinement confinement) =>
        confinement.AllowedFolders.Any(pattern => FolderPattern.Matches(enginePath, pattern));

    private static string Describe(NamespaceConfinement confinement) =>
        confinement.AllowedFolders.Count == 0 ? "no folder" : string.Join(", ", confinement.AllowedFolders);
}
