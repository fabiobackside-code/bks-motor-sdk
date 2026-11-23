using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Bks.Engine.Tests.Architecture.Samples;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class ApprovedSurfaceTests
{
    private const string TypeLine = "T:Bks.Engine.Tests.Architecture.Samples.BksSampleApproved";
    private const string MemberLine = "M:Bks.Engine.Tests.Architecture.Samples.BksSampleApproved.Describe(System.Int32)";

    private static readonly IReadOnlySet<string> Documented = ApprovedSurfaceDetector.ReadDocumented(
        $"<doc><members><member name=\"{TypeLine}\" /><member name=\"{MemberLine}\" /></members></doc>");

    [Fact]
    public void NoViolation_InRealCode()
    {
        var approved = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "PublicApi", "Bks.Engine.publicapi.txt"));
        var documented = ApprovedSurfaceDetector.ReadDocumented(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Bks.Engine.xml")));

        var violations = ApprovedSurfaceDetector.Inspect(Assembly.Load("Bks.Engine").GetExportedTypes(), approved, documented);

        Assert.Empty(violations);
    }

    [Fact]
    public void DetectsPlanted_MemberMissingFromTheList()
    {
        var violation = Assert.Single(ApprovedSurfaceDetector.Inspect([typeof(BksSampleApproved)], [TypeLine], Documented));

        Assert.Contains(MemberLine, violation, StringComparison.Ordinal);
    }

    [Fact]
    public void DetectsPlanted_LineWithoutMember()
    {
        var ghost = "M:Bks.Engine.Tests.Architecture.Samples.BksSampleApproved.Gone";

        var violation = Assert.Single(ApprovedSurfaceDetector.Inspect([typeof(BksSampleApproved)], [TypeLine, MemberLine, ghost], Documented));
        Assert.Contains(ghost, violation, StringComparison.Ordinal);
    }

    [Fact]
    public void DetectsPlanted_MemberWithoutDocumentation()
    {
        var documented = Documented.Where(id => id != MemberLine).ToHashSet(StringComparer.Ordinal);

        var violation = Assert.Single(ApprovedSurfaceDetector.Inspect([typeof(BksSampleApproved)], [TypeLine, MemberLine], documented));
        Assert.Contains(MemberLine, violation, StringComparison.Ordinal);
    }

    [Fact]
    public void AcceptsLegitimate_ListAndDocumentationUpToDate()
    {
        Assert.Empty(ApprovedSurfaceDetector.Inspect([typeof(BksSampleApproved)], [TypeLine, MemberLine], Documented));
    }

    [Fact]
    public void AcceptsLegitimate_ListInAnotherOrderWithBlankLines()
    {
        Assert.Empty(ApprovedSurfaceDetector.Inspect([typeof(BksSampleApproved)], [MemberLine, "", TypeLine], Documented));
    }

    [Fact]
    public void AcceptsLegitimate_EnumWithoutTheRuntimeField()
    {
        string[] lines = ["T:Bks.Engine.Tests.Architecture.Samples.BksSampleApprovedKind", "F:Bks.Engine.Tests.Architecture.Samples.BksSampleApprovedKind.Only"];
        var documented = ApprovedSurfaceDetector.ReadDocumented(
            $"<doc><members><member name=\"{lines[0]}\" /><member name=\"{lines[1]}\" /></members></doc>");

        Assert.Empty(ApprovedSurfaceDetector.Inspect([typeof(BksSampleApprovedKind)], lines, documented));
    }

    [Fact]
    public void AcceptsLegitimate_DelegateWithoutTheRuntimeMembers()
    {
        string[] lines = ["T:Bks.Engine.Tests.Architecture.Samples.BksSampleApprovedCall"];
        var documented = ApprovedSurfaceDetector.ReadDocumented($"<doc><members><member name=\"{lines[0]}\" /></members></doc>");

        Assert.Empty(ApprovedSurfaceDetector.Inspect([typeof(BksSampleApprovedCall)], lines, documented));
    }
}
