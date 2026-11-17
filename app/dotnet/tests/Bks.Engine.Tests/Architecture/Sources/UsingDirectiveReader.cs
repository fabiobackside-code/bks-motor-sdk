using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Bks.Engine.Tests.Architecture.Sources;

/// <summary>A <c>using</c> directive and the namespace it brings in.</summary>
internal sealed record UsingDirective(int Line, string Namespace, string Text);

/// <summary>Reads the <c>using</c> directives of a C# file: plain, <c>static</c>, alias and <c>global</c>.</summary>
internal static partial class UsingDirectiveReader
{
    /// <summary>The directives of <paramref name="content"/>, in order.</summary>
    public static IReadOnlyList<UsingDirective> Read(string content) =>
        content.Split('\n')
            .Select((line, index) => (Match: Directive().Match(line), Line: index + 1))
            .Where(item => item.Match.Success)
            .Select(item => new UsingDirective(item.Line, Target(item.Match.Groups["target"].Value), item.Match.Value.Trim()))
            .ToList();

    /// <summary>True when <paramref name="ns"/> is <paramref name="prefix"/> or a namespace below it.</summary>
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
