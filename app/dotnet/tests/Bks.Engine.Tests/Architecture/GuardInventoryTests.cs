using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Bks.Engine.Tests.Architecture.Documents;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class GuardInventoryTests
{
    private const string ArchitectureNamespace = "Bks.Engine.Tests.Architecture";
    private const int GuardCount = 13;
    private const int MinimumArchitectureTests = 30;

    private static readonly string[] RequiredPrefixes = ["NoViolation", "DetectsPlanted", "AcceptsLegitimate"];

    private static IReadOnlyList<Type> Detectors => typeof(GuardInventoryTests).Assembly.GetTypes()
        .Where(type => type.Namespace == ArchitectureNamespace && type.IsAbstract && type.IsSealed)
        .Where(type => type.Name.EndsWith("Detector", StringComparison.Ordinal))
        .ToList();

    private static IEnumerable<MethodInfo> ArchitectureTests => typeof(GuardInventoryTests).Assembly.GetTypes()
        .Where(type => type.Namespace?.StartsWith(ArchitectureNamespace, StringComparison.Ordinal) == true)
        .SelectMany(type => type.GetMethods())
        .Where(method => method.GetCustomAttribute<FactAttribute>() is not null);

    [Fact]
    public void Inventory_HasThirteenDetectors()
    {
        Assert.Equal(GuardCount, Detectors.Count);
    }

    [Fact]
    public void Inventory_EachDetectorHasTheThreeTests()
    {
        foreach (var detector in Detectors)
        {
            var tests = typeof(GuardInventoryTests).Assembly.GetType($"{ArchitectureNamespace}.{detector.Name[..^"Detector".Length]}Tests");

            Assert.True(tests is not null, $"{detector.Name} has no test class");
            var names = tests!.GetMethods().Select(method => method.Name).ToList();
            Assert.All(RequiredPrefixes, prefix => Assert.Contains(names, name => name.StartsWith(prefix, StringComparison.Ordinal)));
        }
    }

    [Fact]
    public void Inventory_ArchitectureSuiteIsLargeEnoughAndNothingIsSkipped()
    {
        var tests = ArchitectureTests.ToList();

        Assert.True(tests.Count >= MinimumArchitectureTests, $"{tests.Count} tests in Architecture/");
        Assert.DoesNotContain(tests, method => method.GetCustomAttribute<FactAttribute>()!.Skip is not null);
    }

    [Fact]
    public void Inventory_NoRuleListCopiedIntoDetectors()
    {
        var names = RuleNames(NormativeDocumentReader.LoadPackages(AppContext.BaseDirectory));
        var root = SourceTree.FindDotnetRoot(AppContext.BaseDirectory);
        var architecture = Path.Combine(root, "tests", "Bks.Engine.Tests", "Architecture");

        var copies = Directory.EnumerateFiles(architecture, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.EndsWith("Tests.cs", StringComparison.Ordinal) && !path.Contains("Samples", StringComparison.Ordinal))
            .SelectMany(path => names.Where(name => File.ReadAllText(path).Contains($"\"{name}\"", StringComparison.Ordinal))
                .Select(name => $"{Path.GetFileName(path)}: \"{name}\""))
            .ToList();

        Assert.Empty(copies);
    }

    private static IReadOnlyList<string> RuleNames(PackagesDocument document) =>
        document.Packages.Select(package => package.Name)
            .Concat(document.ForbiddenPackages)
            .Concat(document.Roles.SelectMany(role => role.AllowedPrefixes))
            .Concat(document.TransportBoundary.Select(confinement => confinement.Namespace))
            .Concat(document.NamedExceptions.Select(confinement => confinement.Namespace))
            .Distinct(StringComparer.Ordinal)
            .ToList();
}
