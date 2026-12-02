using System.Collections.Generic;
using System.Linq;
using Bks.Engine.Tests.Architecture.Documents;
using Bks.Engine.Tests.Architecture.Sources;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Guarda da fronteira de transporte: namespace confinado só é referenciado das pastas que ele lista.</summary>
internal static class TransportBoundaryDetector
{
    /// <summary>As violações em <paramref name="files"/>; arquivo fora de <c>src/Bks.Engine/</c> não é inspecionado.</summary>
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
