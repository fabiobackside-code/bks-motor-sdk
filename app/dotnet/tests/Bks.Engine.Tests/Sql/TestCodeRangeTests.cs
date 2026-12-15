using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Sql;

public sealed partial class TestCodeRangeTests
{
    private const string SuiteFolder = "tests/Bks.Engine.Tests";

    // Os testes da API de exemplo conferem os códigos dela, que são dessa faixa.
    private const string SampleApiTests = "SampleApi";

    [Fact]
    public void Suite_DoesNotUse_TheSampleApiRange()
    {
        var root = SourceTree.FindDotnetRoot(Directory.GetCurrentDirectory());
        var suite = Path.Combine(root, SuiteFolder);

        var offenders = Directory.EnumerateFiles(suite, "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".cs") || path.EndsWith(".sql"))
            .Where(path => !IsBuildOutput(Path.GetRelativePath(suite, path)))
            .Where(path => !Path.GetFileName(path).StartsWith(SampleApiTests, StringComparison.Ordinal))
            .Where(path => SampleApiRange().IsMatch(File.ReadAllText(path)))
            .Select(path => Path.GetRelativePath(suite, path))
            .ToList();

        Assert.Empty(offenders);
    }

    private static bool IsBuildOutput(string relative) =>
        relative.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .Any(part => part is "bin" or "obj");

    // A faixa 622xx é da academia na API de exemplo; o teste não pode conter o próprio padrão.
    [GeneratedRegex(@"(?<!\d)622\d{2}(?!\d)")]
    private static partial Regex SampleApiRange();
}
