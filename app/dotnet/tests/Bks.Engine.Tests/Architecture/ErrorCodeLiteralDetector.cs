using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Bks.Engine.Tests.Architecture.Sources;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Guarda de código solto: inteiro de 40000 a 79999 no motor só existe em <c>BksErrorCodes</c>.</summary>
internal static partial class ErrorCodeLiteralDetector
{
    private const string CodesFile = "src/Bks.Engine/Sessions/Results/BksErrorCodes.cs";

    private static readonly HashSet<int> RangeBounds = [40000, 49999, 50000, 59999, 60000, 69999, 70000, 79999];

    /// <summary>As violações em <paramref name="files"/>; arquivo fora de <c>src/Bks.Engine/</c> não é inspecionado.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<SourceFile> files) =>
        files
            .Where(file => SourceTree.EngineRelative(file) is not null && file.RelativePath != CodesFile)
            .SelectMany(file => Violations(file))
            .ToList();

    private static IEnumerable<string> Violations(SourceFile file) =>
        file.Content.Split('\n')
            .Select((line, index) => (Code: StripStringsAndComments(line), Number: index + 1))
            .SelectMany(line => CodeLiteral().Matches(line.Code)
                .Select(match => int.Parse(match.Value))
                .Where(value => !RangeBounds.Contains(value))
                .Select(value => $"{file.RelativePath}:{line.Number}: literal {value} fora de BksErrorCodes"));

    private static string StripStringsAndComments(string line)
    {
        var code = StringLiteral().Replace(line, "\"\"");
        var comment = code.IndexOf("//", System.StringComparison.Ordinal);
        return comment < 0 ? code : code[..comment];
    }

    [GeneratedRegex(@"(?<![\w.])[4-7]\d{4}(?![\w.])")]
    private static partial Regex CodeLiteral();

    [GeneratedRegex(@"\$?@?""(?:[^""\\]|\\.)*""")]
    private static partial Regex StringLiteral();
}
