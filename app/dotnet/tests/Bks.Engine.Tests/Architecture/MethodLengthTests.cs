using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Bks.Engine.Tests.Architecture.Samples;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class MethodLengthTests
{
    private const int Ceiling = 30;

    private static readonly string[] Exempted = [];

    [Fact]
    public void EngineTree_HasNoMethodAboveTheCeiling()
    {
        var files = SourceTree.ReadEngineSources(AppContext.BaseDirectory)
            .Where(file => file.RelativePath.StartsWith("src/Bks.Engine/", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(files);
        var above = files.SelectMany(file => MethodLength.Above(file.Content, Ceiling)
                .Where(method => !Exempted.Contains($"{file.RelativePath}:{method.Name}", StringComparer.Ordinal))
                .Select(method => $"{file.RelativePath}: {method.Name} com {method.Lines} linhas"))
            .ToList();
        Assert.True(above.Count == 0, string.Join("; ", above));
    }

    [Fact]
    public void ExemptionList_IsEmpty()
    {
        Assert.Empty(Exempted);
    }

    [Fact]
    public void DetectsPlanted_MethodOf31Lines_ByName()
    {
        var method = Assert.Single(MethodLength.Above(MethodLengthSamples.Planted, Ceiling));

        Assert.Equal(("TooLong", 31), (method.Name, method.Lines));
    }

    [Fact]
    public void Measures_BlockAndExpressionBodies()
    {
        var methods = MethodLength.Of(MethodLengthSamples.Planted).ToDictionary(method => method.Name, method => method.Lines);

        Assert.Equal(30, methods["AtTheCeiling"]);
        Assert.Equal(2, methods["Short"]);
        Assert.False(methods.ContainsKey("Planted"));
    }
}

/// <summary>The lines of each method in a C# source, from the signature to the end of the body.</summary>
internal static partial class MethodLength
{
    public sealed record Method(string Name, int Lines, string Body);

    public static IEnumerable<Method> Above(string source, int ceiling) => Of(source).Where(method => method.Lines > ceiling);

    public static IEnumerable<Method> Of(string source)
    {
        var lines = source.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        for (var start = 0; start < lines.Length; start++)
        {
            var signature = Signature().Match(lines[start]);
            if (!signature.Success || TypeDeclaration().IsMatch(lines[start]))
            {
                continue;
            }

            var end = EndOf(lines, start);
            yield return new Method(signature.Groups["name"].Value, end - start + 1, string.Join('\n', lines[start..(end + 1)]));
        }
    }

    private static int EndOf(string[] lines, int start)
    {
        var parens = 0;
        var braces = 0;
        var opened = false;
        for (var index = start; index < lines.Length; index++)
        {
            foreach (var character in lines[index])
            {
                parens += character == '(' ? 1 : character == ')' ? -1 : 0;
                if (character == '{')
                {
                    braces++;
                    opened = true;
                }
                else if (character == '}')
                {
                    braces--;
                }
            }

            var expression = !opened && lines[index].TrimEnd().EndsWith(';') && parens == 0;
            if (expression || (opened && braces == 0))
            {
                return index;
            }
        }

        return lines.Length - 1;
    }

    [GeneratedRegex(@"^\s*(?:(?:public|private|internal|protected|static|async|override|virtual|sealed|abstract|new|partial)\s+)+[\w<>\[\],\.\?\s]*?(?<name>\w+)\s*(?:<[^>]*>)?\s*\(")]
    private static partial Regex Signature();

    [GeneratedRegex(@"\b(?:class|record|struct|interface|delegate)\b")]
    private static partial Regex TypeDeclaration();
}
