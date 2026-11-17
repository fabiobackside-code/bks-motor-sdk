using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Bks.Engine.Tests.Architecture.Documents;
using Bks.Engine.Tests.Architecture.Samples;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class PortPurityTests
{
    private const string PortNamespace = "Bks.Engine.Extensibility";

    private static readonly IReadOnlyList<string> ConfinedNamespaces = NormativeDocumentReader
        .LoadPackages(AppContext.BaseDirectory)
        .TransportBoundary
        .Select(confinement => confinement.Namespace)
        .ToList();

    [Fact]
    public void NoViolation_InRealCode()
    {
        var ports = Assembly.Load("Bks.Engine").GetExportedTypes()
            .Where(type => type.IsInterface && type.Namespace == PortNamespace);

        Assert.Empty(PortPurityDetector.Inspect(ports, ConfinedNamespaces));
    }

    [Fact]
    public void DetectsPlanted_SynchronousMethod()
    {
        var violation = Assert.Single(PortPurityDetector.Inspect([typeof(IBksSyncPort)], ConfinedNamespaces));

        Assert.Contains("Run", violation, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(typeof(IBksDriverParameterPort), "System.Data.Common")]
    [InlineData(typeof(IBksTransportReturnPort), "System.Net.Http")]
    public void DetectsPlanted_TransportOrDriverTypeInSignature(Type port, string expectedNamespace)
    {
        var violation = Assert.Single(PortPurityDetector.Inspect([port], ConfinedNamespaces));

        Assert.Contains(expectedNamespace, violation, StringComparison.Ordinal);
    }

    [Fact]
    public void AcceptsLegitimate_TaskAndValueTaskReturns()
    {
        Assert.Empty(PortPurityDetector.Inspect([typeof(IBksAsyncPort)], ConfinedNamespaces));
    }
}
