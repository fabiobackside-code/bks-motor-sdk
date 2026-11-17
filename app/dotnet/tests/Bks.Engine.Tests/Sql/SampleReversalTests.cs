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

        var executed = await SptAsync(connection, Reversal, ExecuteRegister, "k-2", $$"""{"original_transaction_id": {{original}}}""");

        Assert.Equal(0, executed["p_status"]);
        var reversal = (long)executed["p_transaction_id"]!;
        Assert.Equal($"P|f|{original}", await RowAsync(connection, reversal, "reversal_of"));
        Assert.Equal($"C|t|{reversal}", await RowAsync(connection, original, "reversal_transaction_id"));

        var cancelled = await SptAsync(connection, Reversal, CancelRegister, "k-2", $$"""{"original_transaction_id": {{original}}}""", reversal);

        Assert.Equal(0, cancelled["p_status"]);
        Assert.Equal("C|f|", await RowAsync(connection, original, "reversal_transaction_id"));
        Assert.Equal($"P|t|{original}", await RowAsync(connection, reversal, "reversal_of"));
    }

    private static Task<string> RowAsync(NpgsqlConnection connection, long id, string link) =>
        SqlTestKit.ScalarAsync<string>(connection, $"""
            SELECT status || '|' || (reversed_at IS NOT NULL)::text::char || '|' || coalesce({link}::text, '')
            FROM bks.business_log WHERE transaction_id = {id}
            """);
}
