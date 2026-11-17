using System;
using System.Linq;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class CommentBudgetTests
{
    [Fact]
    public void NoViolation_InRealCode()
    {
        var files = SourceTree.ReadEngineSources(AppContext.BaseDirectory);

        Assert.Empty(CommentBudgetDetector.Inspect(files));
    }

    [Theory]
    [InlineData("// 🔴 cuidado")]
    [InlineData("// ⚠️ cuidado")]
    [InlineData("// 🟡 cuidado")]
    [InlineData("// ✅ feito")]
    [InlineData("// 📌 nota")]
    [InlineData("// ❌ errado")]
    [InlineData("// Ver ARCHITECTURE.md")]
    [InlineData("/// Ver README para o resto")]
    [InlineData("// See ARCHITECTURE for details")]
    [InlineData("// [ADR-001] decide isto")]
    [InlineData("// cobre o CA-12")]
    [InlineData("// entra na TASK-007")]
    [InlineData("// só na fase F2")]
    public void DetectsPlanted_ForbiddenContent(string comment)
    {
        Assert.Single(CommentBudgetDetector.Inspect([Planted(comment)]));
    }

    [Theory]
    [InlineData("//", 6)]
    [InlineData("    //", 6)]
    public void DetectsPlanted_BlockAboveFiveLines(string marker, int lines)
    {
        var block = string.Join('\n', Enumerable.Range(1, lines).Select(line => $"{marker} linha {line}"));

        Assert.Single(CommentBudgetDetector.Inspect([Planted(block)]));
    }

    [Fact]
    public void DetectsPlanted_MixedSlashesCountAsOneBlock()
    {
        var block = "// a\n/// b\n// c\n/// d\n// e\n/// f";

        Assert.Single(CommentBudgetDetector.Inspect([Planted(block)]));
    }

    [Theory]
    [InlineData("// a\n// b\n// c\n// d\n// e")]
    [InlineData("// a\n// b\n// c\n\n// d\n// e\n// f")]
    [InlineData("// a\n// b\n// c\nvar x = 1;\n// d\n// e\n// f")]
    [InlineData("var s = \"[ADR-001] Ver ARCHITECTURE.md 🔴 TASK-007\";")]
    public void AcceptsLegitimate_ShortBlocksAndTextOutsideComments(string content)
    {
        Assert.Empty(CommentBudgetDetector.Inspect([Planted(content)]));
    }

    [Fact]
    public void AcceptsLegitimate_FileOutsideEngine()
    {
        var file = new SourceFile("samples/Bks.Engine.Sample.Api/Program.cs", "// [ADR-001] Ver ARCHITECTURE.md");

        Assert.Empty(CommentBudgetDetector.Inspect([file]));
    }

    private static SourceFile Planted(string content) =>
        new("src/Bks.Engine/Sessions/Sample.cs", $"namespace Bks.Engine.Sessions;\n\n{content}\n");
}
