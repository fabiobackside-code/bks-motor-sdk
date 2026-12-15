using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Sql.SqlRoutines;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class ReversalRoutineTests(PostgreSqlFixture fixture)
{
    private const string Source = "bks.spx_reverse_transaction";

    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task Refuses_MissingOriginal_With60600()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var reversal = await ExecuteStageOneAsync(connection, "k-2");

        await AssertRefusedAsync(connection, 60600, () => ReverseAsync(connection, reversal + 1000, reversal));
    }

    [Fact]
    public async Task Refuses_OriginalThatIsAReversal_With60601()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var original = await ConfirmedAsync(connection, "k-1");
        var firstReversal = await ReversalAsync(connection, "k-2", original);
        var secondReversal = await ExecuteStageOneAsync(connection, "k-3");

        await AssertRefusedAsync(connection, 60601, () => ReverseAsync(connection, firstReversal, secondReversal));
    }

    [Fact]
    public async Task Refuses_PendingOriginal_With60602()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var original = await ExecuteStageOneAsync(connection, "k-1");
        var reversal = await ExecuteStageOneAsync(connection, "k-2");

        await AssertRefusedAsync(connection, 60602, () => ReverseAsync(connection, original, reversal));
    }

    [Fact]
    public async Task Refuses_AlreadyMarkedOriginal_With60603()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var original = await ConfirmedAsync(connection, "k-1");
        await SqlTestKit.ExecuteAsync(connection, $"UPDATE bks.business_log SET reversed_at = now() WHERE transaction_id = {original}");
        var reversal = await ExecuteStageOneAsync(connection, "k-2");

        await AssertRefusedAsync(connection, 60603, () => ReverseAsync(connection, original, reversal));
    }

    [Fact]
    public async Task Refuses_UndoOfAConfirmedReversal_With60604()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var original = await ConfirmedAsync(connection, "k-1");
        var reversal = await ReversalAsync(connection, "k-2", original);
        await LogAsync(connection, new LogCall(1, ConfirmRegister, "k-2", TransactionSeqLogId: reversal, Input: "{}"));
        await SqlTestKit.ExecuteAsync(connection,
            $"UPDATE bks.business_log SET reversed_at = now(), reversal_transaction_id = {reversal} WHERE transaction_id = {original}");

        await AssertRefusedAsync(connection, 60604, () => ReverseAsync(connection, original, reversal, undo: true));
    }

    [Fact]
    public async Task Marks_TheConfirmedOriginal_AndUndoesTheMark()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var original = await ConfirmedAsync(connection, "k-1");
        var reversal = await ReversalAsync(connection, "k-2", original);

        var mark = await ReverseAsync(connection, original, reversal);

        Assert.Equal(1, mark["p_rows"]);
        Assert.Null(mark["p_error"]);
        Assert.Equal($"C|t|{reversal}", await MarkOfAsync(connection, original));

        var undo = await ReverseAsync(connection, original, reversal, undo: true);

        Assert.Equal(1, undo["p_rows"]);
        Assert.Null(undo["p_error"]);
        Assert.Equal("C|f|", await MarkOfAsync(connection, original));
    }

    [Fact]
    public async Task Undo_ByAnotherReversal_IsSilent_AndKeepsTheMark()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var original = await ConfirmedAsync(connection, "k-1");
        var reversal = await ReversalAsync(connection, "k-2", original);
        await ReverseAsync(connection, original, reversal);
        var otherOriginal = await ConfirmedAsync(connection, "k-3");
        var otherReversal = await ReversalAsync(connection, "k-4", otherOriginal);
        var before = await SnapshotAsync(connection);

        var undo = await ReverseAsync(connection, original, otherReversal, undo: true);

        Assert.Equal(0, undo["p_rows"]);
        Assert.Null(undo["p_error"]);
        Assert.Equal(before, await SnapshotAsync(connection));
        Assert.Equal($"C|t|{reversal}", await MarkOfAsync(connection, original));
    }

    private static async Task AssertRefusedAsync(
        NpgsqlConnection connection, int code, System.Func<Task<IReadOnlyDictionary<string, object?>>> call)
    {
        var before = await SnapshotAsync(connection);

        var result = await call();

        using var error = JsonDocument.Parse((string)result["p_error"]!);
        Assert.Equal("Business", error.RootElement.GetProperty("type").GetString());
        Assert.Equal(code, error.RootElement.GetProperty("code").GetInt32());
        Assert.Equal(Source, error.RootElement.GetProperty("source").GetString());
        Assert.Equal(before, await SnapshotAsync(connection));
    }

    private static async Task<long> ConfirmedAsync(NpgsqlConnection connection, string key)
    {
        var id = await ExecuteStageOneAsync(connection, key);
        await LogAsync(connection, new LogCall(1, ConfirmRegister, key, TransactionSeqLogId: id, Input: "{}"));
        return id;
    }

    private static async Task<long> ReversalAsync(NpgsqlConnection connection, string key, long original)
    {
        var row = await LogAsync(connection, new LogCall(1, ExecuteRegister, key, Input: "{}", ReversalOf: original));
        return (long)row["p_transaction_id"]!;
    }

    private static Task<string> MarkOfAsync(NpgsqlConnection connection, long id) =>
        SqlTestKit.ScalarAsync<string>(connection, $"""
            SELECT status || '|' || (reversed_at IS NOT NULL)::text::char || '|' || coalesce(reversal_transaction_id::text, '')
            FROM bks.business_log WHERE transaction_id = {id}
            """);

    private static Task<string> SnapshotAsync(NpgsqlConnection connection) =>
        SqlTestKit.ScalarAsync<string>(connection,
            "SELECT jsonb_agg(to_jsonb(l) ORDER BY l.transaction_id)::text FROM bks.business_log AS l");
}
