using System.Threading.Tasks;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Sql.SqlRoutines;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class SampleReversalTests(PostgreSqlFixture fixture)
{
    private const string Reversal = "bks_sample.spt_sample_note_reversal";

    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task Reversal_MarksTheOriginal_AndItsCancelUndoesTheMark()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var original = await SampleNoteTests.ConfirmedNoteAsync(connection, "k-1");
        await WriteKeyAsync(connection, "k-2", 1);

        var context = ContextOf(original);
        var executed = await SptAsync(connection, Reversal, ExecuteRegister, "k-2", "{}", context: context);

        Assert.Equal(0, executed["p_status"]);
        var reversal = (long)executed["p_transaction_id"]!;
        Assert.Equal($"P|f|{original}", await RowAsync(connection, reversal, "reversal_of"));
        Assert.Equal($"C|t|{reversal}", await RowAsync(connection, original, "reversal_transaction_id"));

        var cancelled = await SptAsync(connection, Reversal, CancelRegister, "k-2", "{}", reversal, context);

        Assert.Equal(0, cancelled["p_status"]);
        Assert.Equal("C|f|", await RowAsync(connection, original, "reversal_transaction_id"));
        Assert.Equal($"P|t|{original}", await RowAsync(connection, reversal, "reversal_of"));
    }

    [Fact]
    public async Task CancelOfTheConfirmedReversal_UndoesTheMarkOnTheOriginal()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var original = await SampleNoteTests.ConfirmedNoteAsync(connection, "k-1");
        await WriteKeyAsync(connection, "k-2", 1);
        var context = ContextOf(original);
        var executed = await SptAsync(connection, Reversal, ExecuteRegister, "k-2", "{}", context: context);
        var reversal = (long)executed["p_transaction_id"]!;
        Assert.Equal(0, (await SptAsync(connection, Reversal, ConfirmRegister, "k-2", "{}", reversal, context))["p_status"]);

        var cancelled = await SptAsync(connection, Reversal, CancelRegister, "k-2", SptConfirmedCancelTests.Errors, reversal, context,
            expectedStatus: "Confirmed", targetStatus: "Reversed");

        Assert.Equal(0, cancelled["p_status"]);
        Assert.Equal("C|f|", await RowAsync(connection, original, "reversal_transaction_id"));
        Assert.Equal($"C|t|{original}", await RowAsync(connection, reversal, "reversal_of"));
    }

    [Theory]
    [InlineData(""", "error": {"type": "Business", "code": 62905, "message": "m", "source": "s"}""", 62905)]
    [InlineData("", 60999)]
    public async Task Cancel_ConcludesTheKey_WithThePayloadError_WhenPresent(string error, int code)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var original = await SampleNoteTests.ConfirmedNoteAsync(connection, "k-95-0");
        await WriteKeyAsync(connection, "k-95-920", 1);
        var payload = $$"""{"compensation": true{{error}}}""";
        var context = ContextOf(original);
        var executed = await SptAsync(connection, Reversal, ExecuteRegister, "k-95-920", payload, context: context);

        var cancelled = await SptAsync(connection, Reversal, CancelRegister, "k-95-920", payload, (long)executed["p_transaction_id"]!, context);

        Assert.Equal(0, cancelled["p_status"]);
        Assert.Equal("3|" + code, await SqlTestKit.ScalarAsync<string>(connection,
            "SELECT status || '|' || (error ->> 'code') FROM bks.idempotency WHERE idempotency_key = 'k-95-920'"));
    }

    private static string ContextOf(long original) => $$"""{"reversal_of": {{original}}}""";

    private static Task<string> RowAsync(NpgsqlConnection connection, long id, string link) =>
        SqlTestKit.ScalarAsync<string>(connection, $"""
            SELECT status || '|' || (reversed_at IS NOT NULL)::text::char || '|' || coalesce({link}::text, '')
            FROM bks.business_log WHERE transaction_id = {id}
            """);
}
