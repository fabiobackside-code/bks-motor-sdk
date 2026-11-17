using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Bks.Engine.Tests.Sql;

public sealed class SptTemplateTests
{
    /// <summary>The block markers the template declares, in the order the blocks must appear.</summary>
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

    private static string ReadTemplate() =>
        File.ReadAllText(Path.Combine(SqlTestKit.ScriptRoot, "templates", "spt_template.sql"));
}
