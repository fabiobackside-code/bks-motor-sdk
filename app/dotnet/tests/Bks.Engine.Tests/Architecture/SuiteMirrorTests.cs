using System;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class SuiteMirrorTests
{
    private static readonly string[] SourceFolders =
        ["Session", "Pipeline", "Contract", "Ports", "Domain", "Database", "Database/PostgreSql"];

    [Fact]
    public void NoViolation_InRealCode()
    {
        var source = SourceTree.ReadFolders(AppContext.BaseDirectory, "src/Bks.Engine/Internal");
        var tests = SourceTree.ReadFolders(AppContext.BaseDirectory, "tests/Bks.Engine.Tests/Internal");

        Assert.NotEmpty(source);
        Assert.Empty(SuiteMirrorDetector.Inspect(source, tests));
    }

    [Fact]
    public void DetectsPlanted_TestFolderWithoutSourcePair()
    {
        var violation = Assert.Single(SuiteMirrorDetector.Inspect(SourceFolders, ["Sample"]));

        Assert.Contains("Internal/Sample", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void DetectsPlanted_NestedTestFolderWithoutSourcePair()
    {
        var violation = Assert.Single(SuiteMirrorDetector.Inspect(SourceFolders, ["Database", "Database/SqlServer"]));

        Assert.Contains("Internal/Database/SqlServer", violation, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Session")]
    [InlineData("Database/PostgreSql")]
    public void AcceptsLegitimate_TestFolderWithSourcePair(string folder)
    {
        Assert.Empty(SuiteMirrorDetector.Inspect(SourceFolders, [folder]));
    }

    [Fact]
    public void AcceptsLegitimate_NoInternalTestTree()
    {
        Assert.Empty(SuiteMirrorDetector.Inspect(SourceFolders, []));
    }
}
