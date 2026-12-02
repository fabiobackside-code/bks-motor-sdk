using System;
using System.Collections.Generic;
using System.Linq;
using Bks.Engine.Tests.Architecture.Documents;
using Bks.Engine.Tests.Architecture.Sources;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Guarda da pureza de domínio: cada <c>using</c> precisa ser permitido pelo papel da pasta do arquivo.</summary>
internal static class DomainPurityDetector
{
    /// <summary>As violações em <paramref name="files"/>; arquivo fora de <c>src/Bks.Engine/</c> não é inspecionado.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<SourceFile> files, IReadOnlyList<FolderRole> roles) =>
        files.SelectMany(file => InspectFile(file, roles)).ToList();

    private static IEnumerable<string> InspectFile(SourceFile file, IReadOnlyList<FolderRole> roles)
    {
        var enginePath = SourceTree.EngineRelative(file);
        if (enginePath is null)
        {
            return [];
        }

        var allowed = AllowedPrefixes(enginePath, roles);
        return UsingDirectiveReader.Read(file.Content)
            .Where(directive => !allowed.Any(prefix => UsingDirectiveReader.IsUnder(directive.Namespace, prefix)))
            .Select(directive => $"{file.RelativePath}:{directive.Line}: '{directive.Namespace}' is not allowed by the folder role");
    }

    private static IReadOnlyList<string> AllowedPrefixes(string enginePath, IReadOnlyList<FolderRole> roles)
    {
        var baseRole = roles.Single(role => role.Folders.Contains(FolderPattern.AllFolders));
        var specific = roles
            .SelectMany(role => role.Folders.Select(folder => (Role: role, Prefix: FolderPattern.Prefix(folder))))
            .Where(item => item.Prefix.Length > 0 && enginePath.StartsWith(item.Prefix, StringComparison.Ordinal))
            .OrderByDescending(item => item.Prefix.Length)
            .Select(item => item.Role)
            .FirstOrDefault();

        return specific is null || specific == baseRole
            ? baseRole.AllowedPrefixes
            : [.. baseRole.AllowedPrefixes, .. specific.AllowedPrefixes];
    }
}
