using System;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Sql.SqlRoutines;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed partial class RoutineShapeTests(PostgreSqlFixture fixture)
{
    private readonly SqlTestKit _kit = new(fixture);

    [Theory]
    [InlineData("spx_idempotency")]
    [InlineData("spx_log_transaction")]
    public async Task StateAndActionComparisons_UseConstants(string routine)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var code = CodeOf(await BodyAsync(connection, routine));

        Assert.Empty(LiteralComparison().Matches(code).Select(match => match.Value));
    }

    [Fact]
    public async Task Idempotency_UsesTheLockedRow_WithoutASubqueryOnTheKey()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var code = CodeOf(await BodyAsync(connection, "spx_idempotency"));

        Assert.DoesNotMatch(KeySubquery(), code);
    }

    [Fact]
    public async Task LogTransaction_HasOneMarkedBlockPerTransition_InOrder()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var body = await BodyAsync(connection, "spx_log_transaction");

        var positions = new[] { "-- [bloco] Execute", "-- [bloco] Confirm", "-- [bloco] Cancel" }
            .Select(marker => body.IndexOf(marker, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.Order(), positions);
    }

    [Fact]
    public async Task LogTransaction_HasNoVariableWrittenAndNeverRead()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var code = CodeOf(await BodyAsync(connection, "spx_log_transaction"));

        var writeOnly = DeclaredVariable().Matches(DeclarationsOf(code)).Select(match => match.Groups["name"].Value)
            .Distinct().Where(name => !IsRead(code, name)).ToList();
        Assert.Empty(writeOnly);
    }

    [Fact]
    public async Task UnexpectedFailure_InASpx_Returns50500_WithTheRoutine_AndNoDatabaseMessage()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var id = await SampleNoteTests.ExecutedNoteAsync(connection, "k-96-1");

        var confirmed = await SptAsync(connection, SampleNoteTests.Note, ConfirmRegister, "k-96-ausente", "{}", id);

        Assert.Equal(50500, confirmed["p_status"]);
        using var error = JsonDocument.Parse((string)confirmed["p_error"]!);
        Assert.Equal(50500, error.RootElement.GetProperty("code").GetInt32());
        Assert.True(error.RootElement.TryGetProperty("routine", out var routine), "p_error sem o campo routine");
        Assert.Matches(@"spx_idempotency.*line \d+", routine.GetString());
        Assert.DoesNotContain("chave ausente", error.RootElement.GetRawText(), StringComparison.Ordinal);
    }

    private static Task<string> BodyAsync(NpgsqlConnection connection, string routine) =>
        SqlTestKit.ScalarAsync<string>(connection, $"""
            SELECT p.prosrc FROM pg_proc AS p JOIN pg_namespace AS n ON n.oid = p.pronamespace
            WHERE n.nspname = 'bks' AND p.proname = '{routine}'
            """);

    private static string CodeOf(string body) =>
        string.Join('\n', body.Split('\n').Select(line => StringLiteral().Replace(line.Split("--")[0], "''")));

    private static bool IsRead(string code, string name)
    {
        var uses = Regex.Matches(code, $@"\b{name}\b").Count;
        var writes = Regex.Matches(code, $@"\bINTO\s+{name}\b|\b{name}\s*:=|,\s*{name}\s*\)\s*;").Count;
        return uses > 1 + writes;
    }

    private static string DeclarationsOf(string code)
    {
        var start = code.IndexOf("DECLARE", StringComparison.OrdinalIgnoreCase);
        var end = Regex.Match(code, @"^\s*BEGIN\b", RegexOptions.Multiline | RegexOptions.IgnoreCase).Index;
        return start >= 0 && end > start ? code[start..end] : string.Empty;
    }

    [GeneratedRegex(@"\b(?:p_status|v_current|v_transition)\s*(?:=|<>|!=|(?:NOT\s+)?IN|(?:NOT\s+)?BETWEEN)\s*\(?\s*\d", RegexOptions.IgnoreCase)]
    private static partial Regex LiteralComparison();

    [GeneratedRegex(@"\(\s*SELECT\b[^;]*?\bFROM\s+bks\.idempotency\b(?!_)", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex KeySubquery();

    [GeneratedRegex(@"^\s*(?<name>v_\w+)\s+(?!constant\b)\w", RegexOptions.Multiline | RegexOptions.IgnoreCase)]
    private static partial Regex DeclaredVariable();

    [GeneratedRegex(@"'(?:[^']|'')*'")]
    private static partial Regex StringLiteral();
}
