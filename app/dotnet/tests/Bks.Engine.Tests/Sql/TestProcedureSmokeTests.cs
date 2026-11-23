using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Sql.SqlRoutines;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class TestProcedureSmokeTests(PostgreSqlFixture fixture)
{
    private const string Hello = """{"text": "olá"}""";
    private const short ValidateExecuteRegister = Validate | Execute | Register;

    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task Script_AppliesTwice_OnTheSameDatabase()
    {
        await using var connection = await _kit.CreateTestProceduresDatabaseAsync();

        await SqlTestKit.ApplyTestProceduresAsync(connection);

        Assert.Equal(11L, await SqlTestKit.ScalarAsync<long>(connection, """
            SELECT count(*) FROM pg_proc AS p JOIN pg_namespace AS n ON n.oid = p.pronamespace
            WHERE n.nspname = 'bks_test' AND p.prokind = 'p'
            """));
    }

    [Fact]
    public async Task ReadsKey_ReturnsTheKeyStatus_InTheExecute()
    {
        await using var connection = await _kit.CreateTestProceduresDatabaseAsync();
        await WriteKeyAsync(connection, "k-1", 1);

        var result = await SptAsync(connection, "bks_test.spt_test_reads_key", ValidateExecuteRegister, "k-1", Hello);

        Assert.Equal(0, result["p_status"]);
        using var output = JsonDocument.Parse((string)result["p_payload_out"]!);
        Assert.Equal(1, output.RootElement.GetProperty("key_status").GetInt32());
    }

    [Theory]
    [InlineData("bks_test.spt_test_execute_fails", 62202, "Business")]
    [InlineData("bks_test.spt_test_business_59000", 59000, "Business")]
    [InlineData("bks_test.spt_test_raise", 50500, "Infrastructure")]
    public async Task Execute_ReturnsTheStatus_OfTheProcedure(string procedure, int status, string type)
    {
        await using var connection = await _kit.CreateTestProceduresDatabaseAsync();

        var result = await SptAsync(connection, procedure, ValidateExecuteRegister, "k-1", Hello);

        Assert.Equal(status, result["p_status"]);
        Assert.Equal(type, ErrorType(result));
    }

    [Fact]
    public async Task Sleep_ExecutesWithoutTimeLimit()
    {
        await using var connection = await _kit.CreateTestProceduresDatabaseAsync();

        var result = await SptAsync(connection, "bks_test.spt_test_sleep", ValidateExecuteRegister, "k-1", Hello);

        Assert.Equal(0, result["p_status"]);
    }

    [Theory]
    [InlineData("bks_test.spt_test_confirm_refuses", 62204)]
    [InlineData("bks_test.spt_test_cancel_fails", 62204)]
    [InlineData("bks_test.spt_test_no_confirm_block", 0)]
    [InlineData("bks_test.spt_test_sleep_confirm", 0)]
    public async Task Confirm_ReturnsTheStatus_OfTheProcedure(string procedure, int status)
    {
        await using var connection = await _kit.CreateTestProceduresDatabaseAsync();
        var id = await ExecutedAsync(connection, procedure);

        var result = await SptAsync(connection, procedure, ConfirmRegister, "k-1", "{}", id);

        Assert.Equal(status, result["p_status"]);
    }

    [Fact]
    public async Task ConfirmOutput_ReturnsOutput_InTheConfirm()
    {
        await using var connection = await _kit.CreateTestProceduresDatabaseAsync();
        var id = await ExecutedAsync(connection, "bks_test.spt_test_confirm_output");

        var result = await SptAsync(connection, "bks_test.spt_test_confirm_output", ConfirmRegister, "k-1", "{}", id);

        Assert.Equal(0, result["p_status"]);
        using var output = JsonDocument.Parse((string)result["p_payload_out"]!);
        Assert.True(output.RootElement.GetProperty("confirmed").GetBoolean());
    }

    [Fact]
    public async Task CancelFails_ReturnsInfrastructure50500_InTheCancel()
    {
        await using var connection = await _kit.CreateTestProceduresDatabaseAsync();
        var id = await ExecutedAsync(connection, "bks_test.spt_test_cancel_fails");

        var result = await SptAsync(connection, "bks_test.spt_test_cancel_fails", CancelRegister, "k-1", "{}", id);

        Assert.Equal(50500, result["p_status"]);
        Assert.Equal("Infrastructure", ErrorType(result));
    }

    [Theory]
    [InlineData("""{"bks": {"rule_in_spt": true}}""", 62207)]
    [InlineData("""{"bks": {"rule_in_spt": false}}""", 0)]
    [InlineData("{}", 0)]
    [InlineData(null, 0)]
    public async Task RuleParity_Validate_RefusesOnlyWithTheRuleOnInTheContext(string? context, int status)
    {
        await using var connection = await _kit.CreateTestProceduresDatabaseAsync();

        var result = await SptAsync(connection, "bks_test.spt_test_rule_parity", Validate, "k-1",
            """{"text": "recusar"}""", context: context);

        Assert.Equal(status, result["p_status"]);
    }

    private static async Task<long> ExecutedAsync(NpgsqlConnection connection, string procedure)
    {
        await WriteKeyAsync(connection, "k-1", 1);
        var executed = await SptAsync(connection, procedure, ValidateExecuteRegister, "k-1", Hello);
        Assert.Equal(0, executed["p_status"]);
        return (long)executed["p_transaction_id"]!;
    }

    private static string ErrorType(IReadOnlyDictionary<string, object?> result)
    {
        using var error = JsonDocument.Parse((string)result["p_error"]!);
        return error.RootElement.GetProperty("type").GetString()!;
    }
}
