using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Bks.Engine.Extensibility;
using Bks.Engine.Internal.Sample;
using Bks.Engine.Sessions;
using Bks.Engine.Tests.Architecture.Documents;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class PublicSurfaceTests
{
    private static readonly IReadOnlyList<string> ConfinedNamespaces = NormativeDocumentReader
        .LoadPackages(AppContext.BaseDirectory)
        .TransportBoundary
        .Select(confinement => confinement.Namespace)
        .ToList();

    private static IReadOnlyList<Type> EngineTypes => Assembly.Load("Bks.Engine").GetExportedTypes();

    [Fact]
    public void NoViolation_InRealCode()
    {
        Assert.Empty(PublicSurfaceDetector.Inspect(EngineTypes, ConfinedNamespaces));
    }

    [Fact]
    public void NoViolation_NoDatabaseInPublicNamespaces()
    {
        Assert.DoesNotContain(EngineTypes, type =>
            type.Namespace!.Contains("PostgreSql", StringComparison.Ordinal) ||
            type.Namespace.Contains("Database", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(typeof(BksSurfaceInternalSample), "Bks.Engine.Internal.Sample")]
    [InlineData(typeof(SampleWithoutPrefix), "SampleWithoutPrefix")]
    [InlineData(typeof(ISamplePort), "ISamplePort")]
    [InlineData(typeof(BksSurfaceKeySample), "Byte[]")]
    [InlineData(typeof(BksSurfaceCryptoSample), "System.Security.Cryptography")]
    [InlineData(typeof(Bks.Engine.Other.BksSurfaceOutsideSample), "Bks.Engine.Other")]
    public void DetectsPlanted_ViolatingType(Type type, string expected)
    {
        var violation = Assert.Single(PublicSurfaceDetector.Inspect([type], ConfinedNamespaces));

        Assert.Contains(expected, violation, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(typeof(BksSurfaceSample))]
    [InlineData(typeof(IBksSamplePort))]
    public void AcceptsLegitimate_PrefixedTypeInPublicArea(Type type)
    {
        Assert.Empty(PublicSurfaceDetector.Inspect([type], ConfinedNamespaces));
    }
}
