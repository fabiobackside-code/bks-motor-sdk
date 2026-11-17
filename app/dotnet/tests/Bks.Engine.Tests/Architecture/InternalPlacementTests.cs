using System;
using System.Reflection;
using Bks.Engine.Sessions;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class InternalPlacementTests
{
    [Fact]
    public void NoViolation_InRealCode()
    {
        Assert.Empty(InternalPlacementDetector.Inspect(Assembly.Load("Bks.Engine").GetTypes()));
    }

    [Fact]
    public void DetectsPlanted_InternalTypeOutsideInternalArea()
    {
        var violation = Assert.Single(InternalPlacementDetector.Inspect([typeof(Bks.Engine.Sessions.SampleHelper)]));

        Assert.Contains("Bks.Engine.Sessions.SampleHelper", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void AcceptsLegitimate_InternalTypeInInternalArea()
    {
        Assert.Empty(InternalPlacementDetector.Inspect([typeof(Bks.Engine.Internal.Session.SampleHelper)]));
    }

    [Fact]
    public void AcceptsLegitimate_CompilerGeneratedType()
    {
        Assert.Empty(InternalPlacementDetector.Inspect([typeof(SampleGenerated)]));
    }

    [Fact]
    public void AcceptsLegitimate_NestedNonPublicType()
    {
        var nested = typeof(BksNestingSample).GetNestedTypes(BindingFlags.NonPublic);

        Assert.NotEmpty(nested);
        Assert.Empty(InternalPlacementDetector.Inspect(nested));
    }

    [Fact]
    public void AcceptsLegitimate_PublicType()
    {
        Assert.Empty(InternalPlacementDetector.Inspect([typeof(BksNestingSample)]));
    }
}
