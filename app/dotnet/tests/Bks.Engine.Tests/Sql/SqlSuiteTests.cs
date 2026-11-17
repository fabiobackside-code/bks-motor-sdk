using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Sql;

public sealed class SqlSuiteTests
{
    private static readonly string SqlNamespace = typeof(SqlSuiteTests).Namespace!;

    [Fact]
    public void NoSqlTest_DeclaresSkip()
    {
        var skipped = typeof(SqlSuiteTests).Assembly.GetTypes()
            .Where(type => type.Namespace == SqlNamespace)
            .SelectMany(type => type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
            .SelectMany(method => method.GetCustomAttributes<FactAttribute>().Select(fact => (method, fact)))
            .Where(pair => pair.fact.Skip is not null || pair.fact.SkipUnless is not null || pair.fact.SkipWhen is not null)
            .Select(pair => $"{pair.method.DeclaringType!.Name}.{pair.method.Name}")
            .ToList();

        Assert.Empty(skipped);
    }

    [Fact]
    public void NoSqlFile_CallsDynamicSkip()
    {
        var dynamicSkip = "Assert." + "Skip";
        var folder = Path.Combine(SourceTree.FindDotnetRoot(AppContext.BaseDirectory), "tests", "Bks.Engine.Tests", "Sql");

        var offenders = Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
            .Where(file => File.ReadAllText(file).Contains(dynamicSkip, StringComparison.Ordinal))
            .Select(Path.GetFileName)
            .ToList();

        Assert.Empty(offenders);
    }
}
