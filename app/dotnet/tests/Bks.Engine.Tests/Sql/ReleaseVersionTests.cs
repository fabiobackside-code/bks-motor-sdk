using System.IO;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Sql;

/// <summary>O pacote e os scripts saem com uma versão só.</summary>
public sealed class ReleaseVersionTests
{
    private static string PackageVersion()
    {
        var root = SourceTree.FindDotnetRoot(System.AppContext.BaseDirectory);
        var project = XDocument.Load(Path.Combine(root, "src", "Bks.Engine", "Bks.Engine.csproj"));
        var version = project.Root!.Element("PropertyGroup")?.Element("Version")?.Value;
        Assert.False(string.IsNullOrWhiteSpace(version), "o Bks.Engine.csproj não declara a Version");
        return version!;
    }

    private static string ScriptVersion(string relativePath, string pattern)
    {
        var text = File.ReadAllText(Path.Combine(SqlTestKit.ScriptRoot, relativePath));
        var match = Regex.Match(text, pattern);
        Assert.True(match.Success, $"versão não encontrada em {relativePath}");
        return match.Groups[1].Value;
    }

    [Fact]
    public void Package_DeclaresTheVersion_OfTheAssembly()
    {
        var assembly = typeof(BksErrorCodes).Assembly.GetName().Version!;

        Assert.Equal(PackageVersion(), assembly.ToString(3));
    }

    [Fact]
    public void InstallationScript_RecordsThePackageVersion()
    {
        var recorded = ScriptVersion(Path.Combine("version", "990-schema_version_1_0_0.sql"), @"VALUES \('(\d+\.\d+\.\d+)'");

        Assert.Equal(PackageVersion(), recorded);
    }

    [Fact]
    public void Verify_ChecksThePackageVersion()
    {
        var checkedVersion = ScriptVersion(Path.Combine("verify", "verify.sql"), @"WHERE version = '(\d+\.\d+\.\d+)'");

        Assert.Equal(PackageVersion(), checkedVersion);
    }
}
