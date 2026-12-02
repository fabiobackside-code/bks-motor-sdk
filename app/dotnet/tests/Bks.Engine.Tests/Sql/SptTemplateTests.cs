using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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
