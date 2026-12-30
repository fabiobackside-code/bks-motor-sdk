using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Bks.Engine.Tests.Architecture;

/// <summary>A transação é da procedure: o código do motor não abre, não marca ponto e não encerra transação.</summary>
public sealed partial class TransactionControlTests
{
    [Fact]
    public void MotorNaoControlaTransacao()
    {
        var root = Path.Combine(CommentBudget.Root, "dotnet", "src", "Bks.Engine");
        var found = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(static path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .SelectMany(static path => File.ReadLines(path).Select((line, index) => (path, line, number: index + 1)))
            .Where(static item => !item.line.TrimStart().StartsWith("//", System.StringComparison.Ordinal) && Forbidden().IsMatch(item.line))
            .Select(static item => $"{Path.GetFileName(item.path)}:{item.number}: {item.line.Trim()}")
            .ToList();

        Assert.NotEmpty(Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories));
        Assert.Empty(found);
    }

    [Theory]
    [InlineData("await connection.BeginTransactionAsync(ct);")]
    [InlineData("batch.BatchCommands.Add(new(\"BEGIN READ ONLY\"));")]
    [InlineData("new NpgsqlCommand(\"SAVEPOINT bks\", connection);")]
    [InlineData("new NpgsqlCommand(\"commit\", connection);")]
    [InlineData("await transaction.RollbackAsync();")]
    [InlineData("    COMMIT;")]
    public void AGuardaPegaCadaForma(string line) => Assert.Matches(Forbidden(), line);

    [GeneratedRegex(@"BeginTransaction|RollbackAsync|CommitAsync|(""|^)\s*(BEGIN|START\s+TRANSACTION|SAVEPOINT|COMMIT|ROLLBACK|RELEASE)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Forbidden();
}
