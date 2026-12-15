using System;
using System.Reflection;
using Bks.Engine.Sessions;
using Bks.Engine.Tests.Architecture.Documents;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class VocabularyTests
{
    private const string Sessions = "Bks.Engine.Sessions";

    [Fact]
    public void NoViolation_InRealCode()
    {
        var entries = NormativeDocumentReader.LoadVocabulary(AppContext.BaseDirectory).Entries;

        Assert.Empty(VocabularyDetector.Inspect(Assembly.Load("Bks.Engine").GetExportedTypes(), entries));
    }

    [Fact]
    public void DetectsPlanted_TypeAbsentFromTheDictionary()
    {
        var violation = Assert.Single(VocabularyDetector.Inspect([typeof(BksSampleAbsent)], []));

        Assert.Contains("BksSampleAbsent", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void DetectsPlanted_DeliveredLineWithoutType()
    {
        var violation = Assert.Single(VocabularyDetector.Inspect([], [Entry("BksGhost", Sessions, VocabularyState.Delivered)]));

        Assert.Contains("BksGhost", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void DetectsPlanted_PlannedLineWithTypeInCode()
    {
        var violation = Assert.Single(VocabularyDetector.Inspect([typeof(BksEarly)], [Entry("BksEarly", Sessions, VocabularyState.Planned)]));

        Assert.Contains("BksEarly", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void DetectsPlanted_TypeInAnotherNamespace()
    {
        var entry = Entry("BksMoved", "Bks.Engine.Hosting", VocabularyState.Delivered);

        var violation = Assert.Single(VocabularyDetector.Inspect([typeof(BksMoved)], [entry]));
        Assert.Contains("Bks.Engine.Hosting", violation, StringComparison.Ordinal);
    }

    [Fact]
    public void AcceptsLegitimate_DeliveredLineMatchingTheType()
    {
        Assert.Empty(VocabularyDetector.Inspect([typeof(BksMatch)], [Entry("BksMatch", Sessions, VocabularyState.Delivered)]));
    }

    [Fact]
    public void AcceptsLegitimate_GenericArityNormalized()
    {
        var entry = Entry("BksSampleResult<T>", Sessions, VocabularyState.Delivered);

        Assert.Empty(VocabularyDetector.Inspect([typeof(BksSampleResult<>)], [entry]));
    }

    [Fact]
    public void AcceptsLegitimate_PlannedLineWithoutType()
    {
        Assert.Empty(VocabularyDetector.Inspect([], [Entry("BksLater", Sessions, VocabularyState.Planned)]));
    }

    private static VocabularyEntry Entry(string type, string ns, VocabularyState state) =>
        new("amostra", type, ns, state);
}
