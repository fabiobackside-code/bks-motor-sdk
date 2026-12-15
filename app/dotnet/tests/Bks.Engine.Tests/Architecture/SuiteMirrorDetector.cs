using System;
using System.Collections.Generic;
using System.Linq;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Guarda do espelho da suíte: toda pasta do <c>Internal/</c> dos testes tem par no <c>Internal/</c> do fonte.</summary>
internal static class SuiteMirrorDetector
{
    /// <summary>As pastas de teste sem par no fonte; as duas listas são relativas ao <c>Internal/</c> de cada uma.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<string> sourceFolders, IEnumerable<string> testFolders)
    {
        var source = sourceFolders.ToHashSet(StringComparer.Ordinal);
        return testFolders
            .Where(folder => !source.Contains(folder))
            .Select(folder => $"tests/Bks.Engine.Tests/Internal/{folder}: no pair in src/Bks.Engine/Internal/")
            .ToList();
    }
}
