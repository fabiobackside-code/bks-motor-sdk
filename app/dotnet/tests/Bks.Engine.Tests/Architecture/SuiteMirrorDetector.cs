using System;
using System.Collections.Generic;
using System.Linq;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Suite mirror guard: every folder of the test <c>Internal/</c> has its pair in the source <c>Internal/</c>.</summary>
internal static class SuiteMirrorDetector
{
    /// <summary>The test folders without a source pair; both lists are relative to their <c>Internal/</c>.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<string> sourceFolders, IEnumerable<string> testFolders)
    {
        var source = sourceFolders.ToHashSet(StringComparer.Ordinal);
        return testFolders
            .Where(folder => !source.Contains(folder))
            .Select(folder => $"tests/Bks.Engine.Tests/Internal/{folder}: no pair in src/Bks.Engine/Internal/")
            .ToList();
    }
}
