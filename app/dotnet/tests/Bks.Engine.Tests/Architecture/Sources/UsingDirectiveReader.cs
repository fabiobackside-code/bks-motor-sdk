using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Bks.Engine.Tests.Architecture.Sources;

/// <summary>Uma diretiva <c>using</c> e o namespace que ela traz.</summary>
internal sealed record UsingDirective(int Line, string Namespace, string Text);

/// <summary>Lê as diretivas <c>using</c> de um arquivo C#: simples, <c>static</c>, alias e <c>global</c>.</summary>
internal static partial class UsingDirectiveReader
{
    /// <summary>As diretivas de <paramref name="content"/>, em ordem.</summary>
    public static IReadOnlyList<UsingDirective> Read(string content) =>
        content.Split('\n')
            .Select((line, index) => (Match: Directive().Match(line), Line: index + 1))
            .Where(item => item.Match.Success)
            .Select(item => new UsingDirective(item.Line, Target(item.Match.Groups["target"].Value), item.Match.Value.Trim()))
            .ToList();

    /// <summary>Verdadeiro quando <paramref name="ns"/> é <paramref name="prefix"/> ou um namespace abaixo dele.</summary>
    public static bool IsUnder(string ns, string prefix) =>
        ns == prefix || ns.StartsWith(prefix + ".", StringComparison.Ordinal);

    private static string Target(string target)
    {
        var withoutGenerics = target.Split('<')[0];
        return withoutGenerics.Trim();
    }

    [GeneratedRegex(@"^\s*(global\s+)?using\s+(static\s+)?(\w+\s*=\s*)?(?<target>[\w\.]+(<[^;]*>)?)\s*;")]
    private static partial Regex Directive();
}
