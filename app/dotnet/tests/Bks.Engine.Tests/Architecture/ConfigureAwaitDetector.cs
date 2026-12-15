using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Bks.Engine.Tests.Architecture.Sources;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Guarda do <c>await</c>: cada um, <c>await using</c> inclusive, leva <c>ConfigureAwait(false)</c> no motor.</summary>
internal static partial class ConfigureAwaitDetector
{
    /// <summary>As violações em <paramref name="files"/>; arquivo fora de <c>src/Bks.Engine/</c> não é inspecionado.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<SourceFile> files) =>
        files
            .Where(file => SourceTree.EngineRelative(file) is not null)
            .SelectMany(Violations)
            .ToList();

    private static IEnumerable<string> Violations(SourceFile file)
    {
        var code = string.Join('\n', file.Content.Split('\n').Select(StripStringsAndComments));
        var start = 0;
        foreach (Match end in StatementEnd().Matches(code + ";"))
        {
            var statement = (code + ";")[start..end.Index];
            if (Await().Count(statement) > ConfigureAwaitFalse().Count(statement))
            {
                yield return $"{file.RelativePath}:{LineOf(code, start + Await().Match(statement).Index)}: await sem ConfigureAwait(false)";
            }

            start = end.Index + 1;
        }
    }

    private static int LineOf(string code, int index) => code[..index].Count(character => character == '\n') + 1;

    private static string StripStringsAndComments(string line)
    {
        var code = StringLiteral().Replace(line, "\"\"");
        var comment = code.IndexOf("//", System.StringComparison.Ordinal);
        return comment < 0 ? code : code[..comment];
    }

    [GeneratedRegex(@"[;{}]")]
    private static partial Regex StatementEnd();

    [GeneratedRegex(@"\bawait\b")]
    private static partial Regex Await();

    [GeneratedRegex(@"\.ConfigureAwait\(\s*false\s*\)")]
    private static partial Regex ConfigureAwaitFalse();

    [GeneratedRegex(@"\$?@?""(?:[^""\\]|\\.)*""")]
    private static partial Regex StringLiteral();
}
