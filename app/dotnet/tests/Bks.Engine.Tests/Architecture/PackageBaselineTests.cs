using System;
using Bks.Engine.Tests.Architecture.Documents;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class PackageBaselineTests
{
    private static readonly PackagesDocument Packages = NormativeDocumentReader.LoadPackages(AppContext.BaseDirectory);

    [Fact]
    public void NoViolation_InRealCode()
    {
        var projects = SourceTree.ReadProjects(AppContext.BaseDirectory);

        Assert.NotEmpty(projects);
        Assert.Empty(PackageBaselineDetector.Inspect(projects, Packages));
    }

    [Theory]
    [InlineData("tests/Bks.Engine.Tests/Bks.Engine.Tests.csproj", "FluentAssertions", "8.0.0")]
    [InlineData("src/Bks.Engine/Bks.Engine.csproj", "StackExchange.Redis", "2.8.0")]
    [InlineData("src/Bks.Engine/Bks.Engine.csproj", "Newtonsoft.Json", "13.0.3")]
    public void DetectsPlanted_PackageOutsideTheProjectList(string path, string package, string version)
    {
        var violation = Assert.Single(PackageBaselineDetector.Inspect([Project(path, package, version)], Packages));

        Assert.Contains(package, violation, StringComparison.Ordinal);
        Assert.Contains(path, violation, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("OpenTelemetry.Api.ProviderBuilderExtensions", "1.18.0", "1.19.1")]
    [InlineData("Microsoft.Extensions.Options", "10.0.14", "a fixar")]
    public void DetectsPlanted_VersionOtherThanTheDocument(string package, string version, string documented)
    {
        var file = Project("src/Bks.Engine/Bks.Engine.csproj", package, version);

        var violation = Assert.Single(PackageBaselineDetector.Inspect([file], Packages));
        Assert.Contains(version, violation, StringComparison.Ordinal);
        Assert.Contains(documented, violation, StringComparison.Ordinal);
    }

    [Fact]
    public void AcceptsLegitimate_ApprovedPackageAtTheDocumentedVersion()
    {
        var file = Project("src/Bks.Engine/Bks.Engine.csproj", "OpenTelemetry.Api.ProviderBuilderExtensions", "1.19.1");

        Assert.Empty(PackageBaselineDetector.Inspect([file], Packages));
    }

    [Fact]
    public void AcceptsLegitimate_VersionAsChildElement()
    {
        var file = new SourceFile(
            "tests/Bks.Engine.Tests/Bks.Engine.Tests.csproj",
            "<Project><ItemGroup><PackageReference Include=\"xunit.v3\"><Version>4.0.1</Version></PackageReference></ItemGroup></Project>");

        Assert.Empty(PackageBaselineDetector.Inspect([file], Packages));
    }

    private static SourceFile Project(string path, string package, string version) =>
        new(path, $"<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup><PackageReference Include=\"{package}\" Version=\"{version}\" /></ItemGroup></Project>");
}
