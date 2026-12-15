using System;
using Bks.Engine.Tests.Architecture.Sources;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

public sealed class ErrorCodeLiteralTests
{
    [Fact]
    public void NoViolation_InRealCode()
    {
        var files = SourceTree.ReadEngineSources(AppContext.BaseDirectory);

        Assert.Empty(ErrorCodeLiteralDetector.Inspect(files));
    }

    [Theory]
    [InlineData("var error = new BksError(BksErrorType.Infrastructure, BksErrorOrigin.Engine, 50105, \"m\");")]
    [InlineData("private const int Timeout = 50104;")]
    [InlineData("return code == 40008;")]
    public void DetectsPlanted_CodeLiteral(string line)
    {
        Assert.Single(ErrorCodeLiteralDetector.Inspect([Planted(line)]));
    }

    [Theory]
    [InlineData("var code = BksErrorCodes.DatabaseFailure;")]
    [InlineData("var text = \"SQLSTATE 42883\";")]
    [InlineData("var text = $\"código {code}, ex.: 50105\";")]
    [InlineData("// o 50105 vem da conexão")]
    [InlineData("/// <summary>Devolve o <c>50107</c>.</summary>")]
    [InlineData("private const int MinFailureCode = 60000;")]
    [InlineData("var size = 123456;")]
    public void AcceptsLegitimate_ConstantStringCommentAndRangeBound(string line)
    {
        Assert.Empty(ErrorCodeLiteralDetector.Inspect([Planted(line)]));
    }

    [Fact]
    public void AcceptsLegitimate_TheCodesFileAndFilesOutsideEngine()
    {
        var codes = new SourceFile("src/Bks.Engine/Sessions/Results/BksErrorCodes.cs", "public const int DatabaseFailure = 50105;");
        var sample = new SourceFile("samples/Bks.Engine.Sample.Api/Clinic/DoctorExecutor.cs", "private const int AlreadyRegistered = 62301;");

        Assert.Empty(ErrorCodeLiteralDetector.Inspect([codes, sample]));
    }

    private static SourceFile Planted(string line) =>
        new("src/Bks.Engine/Internal/Sample.cs", $"namespace Bks.Engine.Internal;\n\n{line}\n");
}
