using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Bks.Engine.Tests.Architecture.Sources;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Comment budget guard: blocks up to five lines, with no severity mark, document pointer or spec code.</summary>
internal static partial class CommentBudgetDetector
{
    private const int MaxBlockLines = 5;

    private static readonly string[] SeverityMarks = ["🔴", "⚠", "🟡", "✅", "📌", "❌"];

    private sealed record CommentLine(int Number, string Text);

    /// <summary>The violations in <paramref name="files"/>; files outside <c>src/Bks.Engine/</c> are not inspected.</summary>
    public static IReadOnlyList<string> Inspect(IEnumerable<SourceFile> files) =>
        files
            .Where(file => SourceTree.EngineRelative(file) is not null)
            .SelectMany(file => Blocks(file.Content, "//").SelectMany(block => InspectBlock(file.RelativePath, block)))
            .ToList();

    /// <summary>The violations in the SQL <paramref name="files"/>, whose comments start with <c>--</c>.</summary>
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
