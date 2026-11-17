using System;
using System.Collections.Generic;
using Bks.Engine.Tests.Architecture.Documents;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class DomainPurityTests
{
    private static readonly IReadOnlyList<FolderRole> Roles =
        NormativeDocumentReader.LoadPackages(AppContext.BaseDirectory).Roles;

    [Fact]
    public void NoViolation_InRealCode()
    {
        var files = SourceTree.ReadEngineSources(AppContext.BaseDirectory);

        Assert.Empty(DomainPurityDetector.Inspect(files, Roles));
    }

    [Theory]
    [InlineData("Sessions")]
    [InlineData("Internal")]
    public void DetectsPlanted_OpenTelemetrySdkOutsideComposition(string folder)
    {
        var violations = DomainPurityDetector.Inspect([Planted(folder, "using OpenTelemetry.Trace;")], Roles);

        var violation = Assert.Single(violations);
        Assert.Contains($"src/Bks.Engine/{folder}/Sample.cs", violation, StringComparison.Ordinal);
        Assert.Contains("OpenTelemetry.Trace", violation, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Sessions")]
    [InlineData("Internal")]
    [InlineData("Internal/Database/PostgreSql")]
    public void DetectsPlanted_CacheAbstractionInAnyFolder(string folder)
    {
        var file = Planted(folder, "using Microsoft.Extensions.Caching.Distributed;");

        Assert.Single(DomainPurityDetector.Inspect([file], Roles));
    }

    [Fact]
    public void AcceptsLegitimate_OpenTelemetrySdkInComposition()
    {
        var file = Planted("Hosting", "using OpenTelemetry.Trace;");

        Assert.Empty(DomainPurityDetector.Inspect([file], Roles));
    }

    [Fact]
    public void AcceptsLegitimate_FileOutsideEngine()
    {
        var file = new SourceFile(
            "samples/Bks.Engine.Sample.Api/Program.cs",
            "using Microsoft.AspNetCore.Builder;\nusing Npgsql;\n");

        Assert.Empty(DomainPurityDetector.Inspect([file], Roles));
    }

    private static SourceFile Planted(string folder, string usingLine) =>
        new($"src/Bks.Engine/{folder}/Sample.cs", $"{usingLine}\n\nnamespace Bks.Engine.Sample;\n");
}
