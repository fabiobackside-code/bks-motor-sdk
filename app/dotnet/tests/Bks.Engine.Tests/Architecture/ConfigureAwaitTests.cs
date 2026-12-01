using System;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class ConfigureAwaitTests
{
    [Fact]
    public void NoViolation_InRealCode()
    {
        var files = SourceTree.ReadEngineSources(AppContext.BaseDirectory);

        Assert.Empty(ConfigureAwaitDetector.Inspect(files));
    }

    [Theory]
    [InlineData("await Task.Delay(1);")]
    [InlineData("await using var c = Open();")]
    [InlineData("var x = Run(async ct => { await Task.Delay(1, ct); });")]
    [InlineData("Use(await First().ConfigureAwait(false), await Second());")]
    public void DetectsPlanted_AwaitWithoutConfigureAwait(string line)
    {
        Assert.Single(ConfigureAwaitDetector.Inspect([Planted(line)]));
    }

    [Theory]
    [InlineData("await Task.Delay(1).ConfigureAwait(false);")]
    [InlineData("await using var c = Open().ConfigureAwait(false);")]
    [InlineData("var text = \"await Task.Delay(1);\";")]
    [InlineData("// await Task.Delay(1);")]
    [InlineData("return Task.Delay(1);")]
    public void AcceptsLegitimate_ConfiguredAwaitStringAndComment(string line)
    {
        Assert.Empty(ConfigureAwaitDetector.Inspect([Planted(line)]));
    }

    [Fact]
    public void AcceptsLegitimate_FilesOutsideEngine()
    {
        var test = new SourceFile("tests/Bks.Engine.Tests/Sample.cs", "await Task.Delay(1);");

        Assert.Empty(ConfigureAwaitDetector.Inspect([test]));
    }

    private static SourceFile Planted(string line) =>
        new("src/Bks.Engine/Internal/Sample.cs", $"namespace Bks.Engine.Internal;\n\n{line}\n");
}
