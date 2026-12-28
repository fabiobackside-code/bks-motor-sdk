using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class CommentBudgetTests
{
    [Fact]
    public void NoViolation_InEngineCode()
    {
        var files = Read(Path.Combine(CommentBudget.Root, "dotnet", "src", "Bks.Engine"), "*.cs");

        Assert.NotEmpty(files);
        Assert.Empty(CommentBudget.Inspect(files, "//"));
    }

    [Fact]
    public void NoViolation_InSample()
    {
        var root = Path.Combine(CommentBudget.Root, "dotnet", "samples");
        var code = Read(root, "*.cs");

        Assert.NotEmpty(code);
        Assert.Empty(CommentBudget.Inspect(code, "//"));
        Assert.Empty(CommentBudget.Inspect(Read(root, "*.sql"), "--"));
    }

    [Fact]
    public void NoViolation_InEngineSql()
    {
        var files = Read(Path.Combine(CommentBudget.Root, "sql", "postgresql"), "*.sql");

        Assert.NotEmpty(files);
        Assert.Empty(CommentBudget.Inspect(files, "--"));
    }

    [Theory]
    [InlineData("// 🔴 cuidado")]
    [InlineData("// ⚠️ cuidado")]
    [InlineData("// 🟡 cuidado")]
    [InlineData("// ✅ feito")]
    [InlineData("// 📌 nota")]
    [InlineData("// ❌ errado")]
    [InlineData("// Ver ARCHITECTURE.md")]
    [InlineData("/// Ver README para o resto")]
    [InlineData("// See ARCHITECTURE for details")]
    [InlineData("// [ADR-001] decide isto")]
    [InlineData("// cobre o CA-12")]
    [InlineData("// entra na TASK-007")]
    [InlineData("// só na fase F2")]
    public void DetectsPlanted_ForbiddenContent(string comment)
    {
        Assert.Single(CommentBudget.Inspect([("Sample.cs", comment)], "//"));
    }

    [Fact]
    public void DetectsPlanted_BlockAboveFiveLines()
    {
        var block = string.Join('\n', Enumerable.Range(1, 6).Select(line => $"    /// linha {line}"));

        Assert.Single(CommentBudget.Inspect([("Sample.cs", block)], "//"));
    }

    [Fact]
    public void DetectsPlanted_SqlBlockAboveFiveLines()
    {
        var block = string.Join('\n', Enumerable.Range(1, 6).Select(line => $"-- linha {line}"));

        Assert.Single(CommentBudget.Inspect([("sample.sql", block)], "--"));
    }

    [Theory]
    [InlineData("// a\n// b\n// c\n// d\n// e")]
    [InlineData("// a\n// b\n// c\n\n// d\n// e\n// f")]
    [InlineData("var s = \"[ADR-001] Ver ARCHITECTURE.md 🔴 TASK-007\";")]
    public void AcceptsLegitimate_ShortBlocksAndTextOutsideComments(string content)
    {
        Assert.Empty(CommentBudget.Inspect([("Sample.cs", content)], "//"));
    }

    private static List<(string Path, string Content)> Read(string root, string pattern) =>
        [.. Directory.EnumerateFiles(root, pattern, SearchOption.AllDirectories)
            .Where(static path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Select(path => (Path.GetRelativePath(root, path), File.ReadAllText(path)))];
}

/// <summary>Bloco de comentário de até cinco linhas, sem marca de severidade, ponteiro para documento ou código de spec.</summary>
internal static partial class CommentBudget
{
    private const int MaxBlockLines = 5;

    private static readonly string[] SeverityMarks = ["🔴", "⚠", "🟡", "✅", "📌", "❌"];

    /// <summary>A pasta <c>app</c>, achada a partir da saída do teste.</summary>
    public static string Root { get; } = FindRoot();

    public static IReadOnlyList<string> Inspect(IEnumerable<(string Path, string Content)> files, string prefix) =>
        [.. files.SelectMany(file => Blocks(file.Content, prefix).SelectMany(block => Violations(file.Path, block)))];

    private static IEnumerable<string> Violations(string path, IReadOnlyList<(int Number, string Text)> block)
    {
        if (block.Count > MaxBlockLines)
        {
            yield return $"{path}:{block[0].Number}: bloco de {block.Count} linhas, acima de {MaxBlockLines}";
        }

        foreach (var (number, text) in block)
        {
            if (SeverityMarks.Any(mark => text.Contains(mark, StringComparison.Ordinal)) || DocumentPointer().IsMatch(text) || SpecCode().IsMatch(text))
            {
                yield return $"{path}:{number}: comentário com conteúdo proibido";
            }
        }
    }

    private static IEnumerable<IReadOnlyList<(int Number, string Text)>> Blocks(string content, string prefix)
    {
        var block = new List<(int Number, string Text)>();
        foreach (var (line, index) in content.Split('\n').Select(static (line, index) => (line.TrimStart(), index)))
        {
            if (line.StartsWith(prefix, StringComparison.Ordinal))
            {
                block.Add((index + 1, line));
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

    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Bks.Engine.slnx")))
            {
                return directory.Parent!.FullName;
            }
        }

        throw new InvalidOperationException("Bks.Engine.slnx não foi achado acima da saída do teste.");
    }

    [GeneratedRegex(@"\b(Ver|See)\s+(ARCHITECTURE|README)", RegexOptions.IgnoreCase)]
    private static partial Regex DocumentPointer();

    [GeneratedRegex(@"\b(ADR|CA|TASK|FEAT|TEST)-\d+|\bF[1-6]\b|\bFase\s+\d")]
    private static partial Regex SpecCode();
}
