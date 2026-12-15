using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Bks.Engine.Tests.Architecture.Sources;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Guarda do orçamento de comentário: blocos de até cinco linhas, sem marca de severidade, ponteiro para documento ou código de spec.</summary>
internal static partial class CommentBudgetDetector
{
    private const int MaxBlockLines = 5;

    private static readonly string[] SeverityMarks = ["🔴", "⚠", "🟡", "✅", "📌", "❌"];

    private sealed record CommentLine(int Number, string Text);

    /// <summary>As violações em <paramref name="files"/>; arquivo fora de <c>src/Bks.Engine/</c> não é inspecionado.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<SourceFile> files) =>
        files
            .Where(file => SourceTree.EngineRelative(file) is not null)
            .SelectMany(file => Blocks(file.Content, "//").SelectMany(block => InspectBlock(file.RelativePath, block)))
            .ToList();

    /// <summary>As violações nos <paramref name="files"/> de SQL, cujo comentário começa com <c>--</c>.</summary>
    public static IReadOnlyList<string> InspectSql(IEnumerable<SourceFile> files) =>
        files
            .Where(file => file.RelativePath.EndsWith(".sql", StringComparison.OrdinalIgnoreCase))
            .SelectMany(file => Blocks(file.Content, "--").SelectMany(block => InspectBlock(file.RelativePath, block)))
            .ToList();

    private static IEnumerable<string> InspectBlock(string path, IReadOnlyList<CommentLine> block)
    {
        if (block.Count > MaxBlockLines)
        {
            yield return $"{path}:{block[0].Number}: comment block of {block.Count} lines, above {MaxBlockLines}";
        }

        foreach (var line in block)
        {
            var reason = ForbiddenContent(line.Text);
            if (reason is not null)
            {
                yield return $"{path}:{line.Number}: comment with {reason}";
            }
        }
    }

    private static string? ForbiddenContent(string text) =>
        SeverityMarks.Any(mark => text.Contains(mark, StringComparison.Ordinal)) ? "a severity mark"
        : DocumentPointer().IsMatch(text) ? "a pointer to a document"
        : SpecCode().IsMatch(text) ? "a spec code"
        : null;

    private static IEnumerable<IReadOnlyList<CommentLine>> Blocks(string content, string prefix)
    {
        var block = new List<CommentLine>();
        foreach (var (line, index) in content.Split('\n').Select((line, index) => (line.TrimStart(), index)))
        {
            if (line.StartsWith(prefix, StringComparison.Ordinal))
            {
                block.Add(new CommentLine(index + 1, line));
                continue;
            }

            if (block.Count > 0)
            {
                yield return block;
                block = [];
            }
        }

        if (block.Count > 0)
        {
            yield return block;
        }
    }

    [GeneratedRegex(@"\b(Ver|See)\s+(ARCHITECTURE|README)", RegexOptions.IgnoreCase)]
    private static partial Regex DocumentPointer();

    [GeneratedRegex(@"\b(ADR|CA|TASK|FEAT|TEST)-\d+|\bF[1-6]\b|\bFase\s+\d")]
    private static partial Regex SpecCode();
}
