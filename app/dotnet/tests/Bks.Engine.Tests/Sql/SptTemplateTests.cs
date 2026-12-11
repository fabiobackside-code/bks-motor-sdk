using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

public sealed class SptTemplateTests
{
    /// <summary>Os marcadores de bloco que o template declara, na ordem em que os blocos precisam aparecer.</summary>
    public static readonly IReadOnlyList<string> BlockMarkers =
    [
        "-- [bloco] Validate",
        "-- [bloco] Guarda do registro",
        "-- [bloco] Registro, etapa 1",
        "-- [bloco] Execute",
        "-- [bloco] Confirm",
        "-- [bloco] Cancel",
        "-- [bloco] Registro, etapa 2",
        "-- [bloco] COMMIT",
    ];

    public static TheoryData<string, string, string> Signature => new()
    {
        { "p_tenant_id", "IN", "text" },
        { "p_user_id", "IN", "text" },
        { "p_approver_id", "IN", "text" },
        { "p_channel", "IN", "text" },
        { "p_device_id", "IN", "text" },
        { "p_transaction_code", "IN", "text" },
        { "p_idempotency_key", "IN", "text" },
        { "p_action", "IN", "smallint" },
        { "p_expected_status", "IN", "text" },
        { "p_target_status", "IN", "text" },
        { "p_reference_date", "IN", "date" },
        { "p_transaction_id", "INOUT", "bigint" },
        { "p_correlation_id", "IN", "uuid" },
        { "p_trace_id", "IN", "text" },
        { "p_span_id", "IN", "text" },
        { "p_context", "IN", "jsonb" },
        { "p_payload", "IN", "jsonb" },
        { "p_payload_out", "INOUT", "jsonb" },
        { "p_error", "INOUT", "jsonb" },
        { "p_status", "INOUT", "integer" },
    };

    [Theory]
    [MemberData(nameof(Signature))]
    public void Template_DeclaresTheParameter_WithItsTypeAndDirection(string name, string direction, string type)
    {
        var prefix = direction == "INOUT" ? @"INOUT\s+" : string.Empty;
        var declaration = new Regex($@"^\s*{prefix}{name}\s+{type}\b", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        var asInout = new Regex($@"^\s*INOUT\s+{name}\b", RegexOptions.Multiline | RegexOptions.IgnoreCase);

        var template = ReadTemplate();

        Assert.Matches(declaration, template);
        Assert.Equal(direction == "INOUT", asInout.IsMatch(template));
    }

    [Fact]
    public void Template_DeclaresTheActionBits_AndPersists()
    {
        var template = ReadTemplate();

        Assert.All(new[] { ("c_validate", 1), ("c_execute", 2), ("c_confirm", 4), ("c_cancel", 8), ("c_register", 16) }, bit =>
            Assert.Matches(new Regex($@"\b{bit.Item1}\s+constant\s+smallint\s*:=\s*{bit.Item2}\b", RegexOptions.IgnoreCase), template));
        Assert.Matches(new Regex(@"\bc_persists\s+constant\s+boolean\b", RegexOptions.IgnoreCase), template);
    }

    [Fact]
    public void Template_DeclaresTheBlocks_InOrder()
    {
        var template = ReadTemplate();

        var positions = BlockMarkers.Select(marker => template.IndexOf(marker, StringComparison.Ordinal)).ToList();

        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.OrderBy(position => position), positions);
    }

    [Fact]
    public void Template_CancelPassesThePayloadError_ToTheRegisterStageTwo()
    {
        var cancelToCommit = Block(ReadTemplate(), "-- [bloco] Cancel", "-- [bloco] COMMIT");

        Assert.Matches(new Regex(@"p_payload\s*->\s*'error'"), cancelToCommit);
    }

    [Fact]
    public void Template_ValidateAndExecute_HaveTheRulePoint_ReadFromTheContext_NotFromTheCatalog()
    {
        var template = ReadTemplate();
        var rulePoint = new Regex(@"p_context\s*->\s*'bks'\s*->>\s*'rule_in_spt'");

        Assert.Matches(rulePoint, Block(template, "-- [bloco] Validate", "-- [bloco] Guarda do registro"));
        Assert.Matches(rulePoint, Block(template, "-- [bloco] Execute", "-- [bloco] Confirm"));
        Assert.DoesNotContain("transaction_catalog", template, StringComparison.OrdinalIgnoreCase);
    }

    public static TheoryData<string> Conforming => new()
    {
        "templates/spt_template.sql",
        "samples/910-spt_sample_note.sql",
        "samples/920-spt_sample_note_reversal.sql",
        "samples/930-spt_sample_note_read.sql",
    };

    [Theory]
    [MemberData(nameof(Conforming))]
    public void Spt_HasTheTemplateBlocks_InOrder(string script)
    {
        var source = ReadScript(script);

        var positions = BlockMarkers.Select(marker => source.IndexOf(marker, StringComparison.Ordinal)).ToList();

        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.OrderBy(position => position), positions);
    }

    public static TheoryData<string> Decided => new()
    {
        "templates/spt_template.sql",
        "samples/910-spt_sample_note.sql",
        "samples/920-spt_sample_note_reversal.sql",
    };

    [Theory]
    [MemberData(nameof(Decided))]
    public void Spt_PassesTheExpectedStatus_ToStageOne_AndBranchesTheCancelOnIt(string script)
    {
        AssertExpectedStatusBranch(ReadScript(script));
    }

    [Fact]
    public void SamplePayment_PassesTheExpectedStatus_ToStageOne_AndBranchesTheCancelOnIt()
    {
        AssertExpectedStatusBranch(SampleApiRefusalTests.SampleSource("sql/130-spt_payment.sql"));
    }

    private static void AssertExpectedStatusBranch(string source)
    {
        Assert.Matches(new Regex(@"p_expected_status\s*=>\s*p_expected_status"), Block(source, "-- [bloco] Registro, etapa 1", "-- [bloco] Execute"));
        var cancel = Block(source, "-- [bloco] Cancel", "-- [bloco] Registro, etapa 2");
        Assert.Matches(new Regex(@"IF\s+p_expected_status\s*=\s*'Confirmed'\s+THEN", RegexOptions.IgnoreCase), cancel);
        Assert.Matches(new Regex(@"\bELSE\b", RegexOptions.IgnoreCase), cancel);
    }

    [Theory]
    [MemberData(nameof(Conforming))]
    public void Spt_CancelPassesThePayloadError_ToTheRegisterStageTwo(string script)
    {
        var cancelToCommit = Block(ReadScript(script), "-- [bloco] Cancel", "-- [bloco] COMMIT");

        Assert.Matches(new Regex(@"p_payload\s*->\s*'error'"), cancelToCommit);
    }

    [Theory]
    [MemberData(nameof(Conforming))]
    public void Spt_Unexpected50500_CarriesTheRoutine_FromTheExceptionContext(string script)
    {
        var handler = Block(ReadScript(script), "WHEN OTHERS THEN", "-- [bloco] COMMIT");

        Assert.Matches(new Regex(@"PG_EXCEPTION_CONTEXT", RegexOptions.IgnoreCase), handler);
        Assert.Matches(new Regex(@"'routine'"), handler);
        Assert.DoesNotMatch(new Regex(@"\bSQLERRM\b|MESSAGE_TEXT", RegexOptions.IgnoreCase), handler);
    }

    public static TheoryData<string> SampleApiSpts => new()
    {
        "sql/110-spt_password_validate.sql",
        "sql/120-spt_balance_get.sql",
        "sql/210-spt_student_create.sql",
        "sql/220-spt_workout_get.sql",
        "sql/310-spt_doctor_create.sql",
        "sql/320-spt_schedule_get.sql",
    };

    [Theory]
    [MemberData(nameof(SampleApiSpts))]
    public void SampleApiSpt_FollowsTheTemplate(string script)
    {
        var source = SampleApiRefusalTests.SampleSource(script);

        var positions = BlockMarkers.Select(marker => source.IndexOf(marker, StringComparison.Ordinal)).ToList();
        Assert.DoesNotContain(-1, positions);
        Assert.Equal(positions.OrderBy(position => position), positions);
        Assert.Matches(new Regex(@"p_payload\s*->\s*'error'"), Block(source, "-- [bloco] Cancel", "-- [bloco] COMMIT"));
        Assert.Contains(BusinessRefusalLine, Block(source, "WHEN OTHERS THEN", "-- [bloco] COMMIT"), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("sql/120-spt_balance_get.sql")]
    [InlineData("sql/220-spt_workout_get.sql")]
    [InlineData("sql/320-spt_schedule_get.sql")]
    public void SampleApiQuery_RefusesInTheExecute_WithRaise(string script)
    {
        var execute = Block(SampleApiRefusalTests.SampleSource(script), "-- [bloco] Execute", "-- [bloco] Confirm");

        Assert.DoesNotMatch(new Regex(@"\bRETURN\s*;"), execute);
        Assert.Equal(Regex.Matches(execute, @"\bp_status\s*:=").Count, Regex.Matches(execute, @"\bRAISE\b").Count);
    }

    private const string BusinessRefusalLine = "-- Recusa de negócio: preencha p_status e p_error e lance a exceção que desfaz o bloco.";

    private static string ReadScript(string relative) => File.ReadAllText(Path.Combine(SqlTestKit.ScriptRoot, relative));

    private static string Block(string template, string startMarker, string endMarker)
    {
        var start = template.IndexOf(startMarker, StringComparison.Ordinal);
        var end = template.IndexOf(endMarker, start, StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start, $"{startMarker} .. {endMarker}");
        return template[start..end];
    }

    private static string ReadTemplate() =>
        File.ReadAllText(Path.Combine(SqlTestKit.ScriptRoot, "templates", "spt_template.sql"));
}

[Collection(PostgreSqlCollection.Name)]
public sealed class SptStageOneRefusalTests(PostgreSqlFixture fixture)
{
    private const string Reversal = "bks_sample.spt_sample_note_reversal";

    private readonly SqlTestKit _kit = new(fixture);

    public static TheoryData<short> Decisions => new() { SqlRoutines.ConfirmRegister, SqlRoutines.CancelRegister };

    [Theory]
    [MemberData(nameof(Decisions))]
    public async Task Template_DecisionOnAnAlreadyDecidedTransaction_Refuses60701_AndChangesNothing(short decision)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await SqlRoutines.InstallTemplateAsync(connection);
        await SqlRoutines.WriteKeyAsync(connection, "k-1", 1);
        var executed = await SqlRoutines.SptAsync(connection, SqlRoutines.TemplateSpt, SqlRoutines.ExecuteRegister, "k-1", "{}");
        var id = Assert.IsType<long>(executed["p_transaction_id"]);
        Assert.Equal(0, (await SqlRoutines.SptAsync(connection, SqlRoutines.TemplateSpt, decision, "k-1", "{}", id))["p_status"]);

        await AssertRefusedAsync(connection, SqlRoutines.TemplateSpt, decision, "k-1", "{}", id);
    }

    [Theory]
    [MemberData(nameof(Decisions))]
    public async Task SampleNote_DecisionOnAnAlreadyDecidedTransaction_Refuses60701_AndChangesNothing(short decision)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var id = await SampleNoteTests.ExecutedNoteAsync(connection, "k-1");
        Assert.Equal(0, (await SqlRoutines.SptAsync(connection, SampleNoteTests.Note, decision, "k-1", "{}", id))["p_status"]);

        await AssertRefusedAsync(connection, SampleNoteTests.Note, decision, "k-1", "{}", id);
    }

    [Theory]
    [MemberData(nameof(Decisions))]
    public async Task SampleReversal_DecisionOnAnAlreadyDecidedTransaction_Refuses60701_AndChangesNothing(short decision)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var original = await SampleNoteTests.ConfirmedNoteAsync(connection, "k-1");
        await SqlRoutines.WriteKeyAsync(connection, "k-2", 1);
        var context = $$"""{"reversal_of": {{original}}}""";
        var executed = await SqlRoutines.SptAsync(connection, Reversal, SqlRoutines.ExecuteRegister, "k-2", "{}", context: context);
        var reversal = Assert.IsType<long>(executed["p_transaction_id"]);
        Assert.Equal(0, (await SqlRoutines.SptAsync(connection, Reversal, decision, "k-2", "{}", reversal, context))["p_status"]);

        await AssertRefusedAsync(connection, Reversal, decision, "k-2", "{}", reversal, context);
    }

    private static async Task AssertRefusedAsync(
        NpgsqlConnection connection, string spt, short decision, string key, string payload, long id, string? context = null)
    {
        var before = await SqlRoutines.SnapshotAsync(connection);

        var again = await SqlRoutines.SptAsync(connection, spt, decision, key, payload, id, context);

        AssertRefusal(again, 60701);
        Assert.Equal(before, await SqlRoutines.SnapshotAsync(connection));
    }

    internal static void AssertRefusal(IReadOnlyDictionary<string, object?> result, int code)
    {
        Assert.Equal(code, result["p_status"]);
        using var error = JsonDocument.Parse(Assert.IsType<string>(result["p_error"]));
        Assert.Equal("Business", error.RootElement.GetProperty("type").GetString());
        Assert.Equal(code, error.RootElement.GetProperty("code").GetInt32());
        Assert.Null(result["p_payload_out"]);
    }
}

[Collection(PostgreSqlCollection.Name)]
public sealed class SptLateExecuteRefusalTests(PostgreSqlFixture fixture)
{
    private const string Note = "bks_sample.spt_sample_note";
    private const string Reversal = "bks_sample.spt_sample_note_reversal";
    private const string ClosedKey = """{"type": "Business", "code": 60708, "message": "m", "source": "s"}""";

    private readonly SqlTestKit _kit = new(fixture);

    public static TheoryData<string> Spts => new() { SqlRoutines.TemplateSpt, Note, Reversal };

    [Theory]
    [MemberData(nameof(Spts))]
    public async Task Execute_WithAKeyAlreadyClosed_Refuses60708_AndWritesNothing(string spt)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await SqlRoutines.InstallTemplateAsync(connection);
        var context = await ContextAsync(connection, spt);
        await SqlRoutines.WriteKeyAsync(connection, "r-13", 1);
        await SqlRoutines.WriteKeyAsync(connection, "r-13", 3, error: ClosedKey);
        var before = await SqlRoutines.SnapshotAsync(connection);

        var late = await SqlRoutines.SptAsync(connection, spt, SqlRoutines.ExecuteRegister, "r-13", SampleNoteTests.Hello, context: context);

        SptStageOneRefusalTests.AssertRefusal(late, 60708);
        Assert.Equal(0L, await SqlTestKit.ScalarAsync<long>(connection, "SELECT count(*) FROM bks.business_log WHERE idempotency_key = 'r-13'"));
        Assert.Equal(before, await SqlRoutines.SnapshotAsync(connection));
    }

    [Theory]
    [MemberData(nameof(Spts))]
    public async Task Execute_WithAKeyStillInProgress_InsertsTheRow_AsToday(string spt)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await SqlRoutines.InstallTemplateAsync(connection);
        var context = await ContextAsync(connection, spt);
        await SqlRoutines.WriteKeyAsync(connection, "r-13", 1);

        var executed = await SqlRoutines.SptAsync(connection, spt, SqlRoutines.ExecuteRegister, "r-13", SampleNoteTests.Hello, context: context);

        Assert.Equal(0, executed["p_status"]);
        Assert.Equal(1L, await SqlTestKit.ScalarAsync<long>(connection, "SELECT count(*) FROM bks.business_log WHERE idempotency_key = 'r-13'"));
    }

    private static async Task<string?> ContextAsync(NpgsqlConnection connection, string spt)
    {
        if (spt != Reversal)
        {
            return null;
        }

        var original = await SampleNoteTests.ConfirmedNoteAsync(connection, "k-0");
        return $$"""{"reversal_of": {{original}}}""";
    }
}

[Collection(PostgreSqlCollection.Name)]
public sealed class SptConfirmedCancelTests(PostgreSqlFixture fixture)
{
    internal const string Errors = """
        {"error": [{"type": "Business", "code": 62902, "message": "o pós falhou", "source": "Application"},
                   {"type": "Infrastructure", "code": 50205, "message": "o pós-processamento crítico falhou e a transação foi desfeita", "source": "Engine"}]}
        """;

    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task Template_CancelOfTheConfirmed_WithExpectedConfirmed_MarksTheRow_AndFailsTheKey()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await SqlRoutines.InstallTemplateAsync(connection);
        await SqlRoutines.WriteKeyAsync(connection, "c-10", 1);
        var executed = await SqlRoutines.SptAsync(connection, SqlRoutines.TemplateSpt, SqlRoutines.ExecuteRegister, "c-10", "{}");
        var id = Assert.IsType<long>(executed["p_transaction_id"]);
        Assert.Equal(0, (await SqlRoutines.SptAsync(connection, SqlRoutines.TemplateSpt, SqlRoutines.ConfirmRegister, "c-10", "{}", id))["p_status"]);

        var cancelled = await SqlRoutines.SptAsync(
            connection, SqlRoutines.TemplateSpt, SqlRoutines.CancelRegister, "c-10", Errors, id, expectedStatus: "Confirmed", targetStatus: "Reversed");

        Assert.Equal(0, cancelled["p_status"]);
        Assert.Equal("C|t|3", await SqlTestKit.ScalarAsync<string>(connection, $"""
            SELECT l.status || '|' || (l.reversed_at IS NOT NULL)::text::char || '|' || i.status
            FROM bks.business_log AS l JOIN bks.idempotency AS i ON i.idempotency_key = l.idempotency_key
            WHERE l.transaction_id = {id}
            """));
    }

    [Fact]
    public async Task Template_CancelOfThePending_WithExpectedConfirmed_Refuses60701_AndChangesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await SqlRoutines.InstallTemplateAsync(connection);
        await SqlRoutines.WriteKeyAsync(connection, "c-10", 1);
        var executed = await SqlRoutines.SptAsync(connection, SqlRoutines.TemplateSpt, SqlRoutines.ExecuteRegister, "c-10", "{}");
        var id = Assert.IsType<long>(executed["p_transaction_id"]);
        var before = await SqlRoutines.SnapshotAsync(connection);

        var cancelled = await SqlRoutines.SptAsync(
            connection, SqlRoutines.TemplateSpt, SqlRoutines.CancelRegister, "c-10", Errors, id, expectedStatus: "Confirmed", targetStatus: "Reversed");

        SptStageOneRefusalTests.AssertRefusal(cancelled, 60701);
        Assert.Equal(before, await SqlRoutines.SnapshotAsync(connection));
    }
}
