using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Bks.Engine.Diagnostics;
using Bks.Engine.Tests.Architecture.Sources;

namespace Bks.Engine.Tests.Architecture;

/// <summary>Guarda da lista de nomes: a lista do ARCHITECTURE e as constantes de <c>BksDiagnostics</c> batem, e nome não vira texto solto.</summary>
internal static partial class TelemetryNamesDetector
{
    private const string Heading = "### A lista de nomes";
    private const string DiagnosticsFile = "src/Bks.Engine/Diagnostics/BksDiagnostics.cs";
    private const string SptPlaceholder = "{spt}";

    /// <summary>Os valores das constantes públicas de <c>BksDiagnostics</c>.</summary>
    public static IReadOnlyList<string> Constants() => [.. typeof(BksDiagnostics)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(field => field.IsLiteral)
        .Select(field => (string)field.GetRawConstantValue()!)];

    /// <summary>A lista do documento: o nome de cada linha e os valores do conjunto fechado dela.</summary>
    public static (IReadOnlyList<string> Names, IReadOnlyList<string> Values) ListOf(string architecture)
    {
        var rows = Section(architecture)
            .Where(line => line.StartsWith('|') && !line.StartsWith("|---", StringComparison.Ordinal))
            .Select(line => line.Trim().Trim('|').Split('|'))
            .Where(cells => cells.Length >= 4 && cells[0].Contains('`'))
            .ToList();
        return ([.. rows.Select(cells => Name(cells[0]))], [.. rows.SelectMany(cells => Ticked(cells[^1]))]);
    }

    /// <summary>A constante fora da lista e o nome da lista sem constante.</summary>
    public static IReadOnlyList<string> ListViolations(string architecture, IReadOnlyList<string> constants)
    {
        var (names, values) = ListOf(architecture);
        if (names.Count == 0)
        {
            return [$"o ARCHITECTURE não tem a seção \"{Heading}\" com a tabela"];
        }

        var listed = names.Concat(values).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. constants.Where(value => !listed.Contains(value)).Select(value => $"constante \"{value}\" fora da lista"),
            .. names.Where(name => !constants.Contains(name)).Select(name => $"nome \"{name}\" da lista sem constante"),
        ];
    }

    /// <summary>O texto solto, no motor fora de <c>BksDiagnostics</c>, igual a um nome da lista.</summary>
    public static IReadOnlyList<string> LiteralViolations(IEnumerable<SourceFile> files, IReadOnlyList<string> names)
    {
        var forbidden = names.Where(name => !name.EndsWith(' ')).ToHashSet(StringComparer.Ordinal);
        return [.. files
            .Where(file => SourceTree.EngineRelative(file) is not null && file.RelativePath != DiagnosticsFile)
            .SelectMany(file => file.Content.Split('\n').Select((line, index) => (Line: line, Number: index + 1))
                .SelectMany(line => StringLiteral().Matches(line.Line)
                    .Select(match => match.Groups["text"].Value)
                    .Where(forbidden.Contains)
                    .Select(text => $"{file.RelativePath}:{line.Number}: \"{text}\" fora de BksDiagnostics")))];
    }

    private static IEnumerable<string> Section(string architecture) =>
        architecture.Split('\n')
            .Select(line => line.TrimEnd('\r'))
            .SkipWhile(line => !line.StartsWith(Heading, StringComparison.Ordinal))
            .Skip(1)
            .TakeWhile(line => !line.StartsWith('#'));

    private static string Name(string cell)
    {
        var name = Ticked(cell).First();
        return name.EndsWith(SptPlaceholder, StringComparison.Ordinal) ? name[..^SptPlaceholder.Length] : name;
    }

    private static IEnumerable<string> Ticked(string cell) => Backticked().Matches(cell).Select(match => match.Groups[1].Value);

    [GeneratedRegex("`([^`]+)`")]
    private static partial Regex Backticked();

    [GeneratedRegex(@"(?<![\w$@])""(?<text>(?:[^""\\]|\\.)*)""")]
    private static partial Regex StringLiteral();
}
