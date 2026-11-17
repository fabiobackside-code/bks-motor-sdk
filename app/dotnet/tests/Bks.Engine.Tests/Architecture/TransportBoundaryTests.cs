using System;
using System.Collections.Generic;
using Bks.Engine.Tests.Architecture.Documents;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class TransportBoundaryTests
{
    private static readonly PackagesDocument Packages = NormativeDocumentReader.LoadPackages(AppContext.BaseDirectory);

    private static IReadOnlyList<NamespaceConfinement> Confinements =>
        [.. Packages.TransportBoundary, .. Packages.NamedExceptions];

    [Fact]
    public void NoViolation_InRealCode()
    {
        var files = SourceTree.ReadEngineSources(AppContext.BaseDirectory);

        Assert.Empty(TransportBoundaryDetector.Inspect(files, Confinements));
    }

    [Theory]
    [InlineData("Sessions", "using Npgsql;")]
    [InlineData("Hosting", "using Npgsql;")]
    [InlineData("Sessions", "using Bks.Engine.Internal.Database.PostgreSql;")]
    [InlineData("Sessions", "using OpenTelemetry.Exporter;")]
    [InlineData("Hosting", "using System.Net.Http;")]
    [InlineData("Internal/Database/PostgreSql", "using System.Net.Http;")]
    [InlineData("Sessions", "using Microsoft.AspNetCore.Builder;")]
    [InlineData("Internal/Pipeline", "using System.Data.Common;")]
    [InlineData("Sessions", "using static Npgsql.NpgsqlConnection;")]
    [InlineData("Sessions", "using Pg = Npgsql;")]
    public void DetectsPlanted_ConfinedNamespaceOutsideItsFolder(string folder, string usingLine)
    {
        var violation = Assert.Single(TransportBoundaryDetector.Inspect([Planted(folder, usingLine)], Confinements));

        Assert.Contains($"src/Bks.Engine/{folder}/Sample.cs", violation, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Internal/Database/PostgreSql", "using Npgsql;")]
    [InlineData("Internal/Database/PostgreSql/Sub", "using Npgsql;")]
    [InlineData("Hosting", "using Bks.Engine.Internal.Database.PostgreSql;")]
    [InlineData("Hosting", "using OpenTelemetry.Exporter;")]
    [InlineData("Sessions", "using System;")]
    public void AcceptsLegitimate_ConfinedNamespaceInsideItsFolder(string folder, string usingLine)
    {
        Assert.Empty(TransportBoundaryDetector.Inspect([Planted(folder, usingLine)], Confinements));
    }

    [Fact]
    public void AcceptsLegitimate_FileOutsideEngine()
    {
        var file = new SourceFile(
            "samples/Bks.Engine.Sample.Api/Program.cs",
            "using Microsoft.AspNetCore.Builder;\nusing Npgsql;\n");

        Assert.Empty(TransportBoundaryDetector.Inspect([file], Confinements));
    }

    private static SourceFile Planted(string folder, string usingLine) =>
        new($"src/Bks.Engine/{folder}/Sample.cs", $"{usingLine}\n\nnamespace Bks.Engine.Sample;\n");
}
