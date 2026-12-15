using System;
using System.IO;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class TelemetryNamesTests
{
    private const string List = """
        ### A lista de nomes

        | Nome | Tipo | Onde aparece | Valores |
        |---|---|---|---|
        | `bks.operation` | atributo | `bks.transaction.duration` | `execute`, `evaluate` |
        | `CALL {spt}` | span | cada chamada à `spt` | — |
        | `bks.transaction.duration` | histograma | o medidor | — |

        ## Seguinte
        """;

    private static readonly string[] Constants = ["bks.operation", "execute", "evaluate", "CALL ", "bks.transaction.duration"];

    [Fact]
    public void NoViolation_InTheListAndInRealCode()
    {
        var architecture = File.ReadAllText(Path.Combine(SourceTree.FindDotnetRoot(AppContext.BaseDirectory), "ARCHITECTURE.md"));
        var (names, _) = TelemetryNamesDetector.ListOf(architecture);

        Assert.Empty(TelemetryNamesDetector.ListViolations(architecture, TelemetryNamesDetector.Constants()));
        Assert.Empty(TelemetryNamesDetector.LiteralViolations(SourceTree.ReadEngineSources(AppContext.BaseDirectory), names));
    }

    [Fact]
    public void DetectsPlanted_ConstantOutsideTheList_AndNameWithoutConstant()
    {
        var violations = TelemetryNamesDetector.ListViolations(List.Replace("bks.transaction.duration", "bks.other.duration"), Constants);

        Assert.Equal(2, violations.Count);
        Assert.Contains(violations, violation => violation.Contains("\"bks.transaction.duration\" fora da lista", StringComparison.Ordinal));
        Assert.Contains(violations, violation => violation.Contains("\"bks.other.duration\" da lista sem constante", StringComparison.Ordinal));
    }

    [Fact]
    public void DetectsPlanted_MissingSection()
    {
        Assert.Single(TelemetryNamesDetector.ListViolations("## Outra coisa", Constants));
    }

    [Theory]
    [InlineData("Source.StartActivity(\"bks.transaction.duration\");")]
    [InlineData("tags.Add(\"bks.operation\", operation);")]
    public void DetectsPlanted_NameAsLooseText(string line)
    {
        var (names, _) = TelemetryNamesDetector.ListOf(List);

        Assert.Single(TelemetryNamesDetector.LiteralViolations([Planted("src/Bks.Engine/Internal/Sample.cs", line)], names));
    }

    [Fact]
    public void AcceptsLegitimate_TheListAsItIs()
    {
        Assert.Empty(TelemetryNamesDetector.ListViolations(List, Constants));
    }

    [Theory]
    [InlineData("src/Bks.Engine/Internal/Sample.cs", "Source.StartActivity(BksDiagnostics.SptSpanPrefix + procedure);")]
    [InlineData("src/Bks.Engine/Internal/Sample.cs", "var prefix = \"CALL \";")]
    [InlineData("src/Bks.Engine/Internal/Sample.cs", "var outcome = \"execute\";")]
    [InlineData("src/Bks.Engine/Diagnostics/BksDiagnostics.cs", "public const string OperationTag = \"bks.operation\";")]
    [InlineData("samples/Bks.Engine.Sample.Api/Program.cs", "var name = \"bks.operation\";")]
    public void AcceptsLegitimate_ConstantPrefixValueAndFilesOutsideTheEngine(string path, string line)
    {
        var (names, _) = TelemetryNamesDetector.ListOf(List);

        Assert.Empty(TelemetryNamesDetector.LiteralViolations([Planted(path, line)], names));
    }

    private static SourceFile Planted(string path, string line) => new(path, $"namespace Bks.Engine.Internal;\n\n{line}\n");
}
