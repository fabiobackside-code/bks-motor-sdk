using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
using static Bks.Engine.Tests.Sql.SqlRoutines;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class RegisterBitTests(PostgreSqlFixture fixture)
{
    private const string Read = "bks_sample.spt_sample_note_read";

    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task PersistingSpt_RefusesExecuteWithoutTheRegisterBit_With50600()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await WriteKeyAsync(connection, "k-1", 1);
        var before = await SnapshotAsync(connection);

        var result = await SptAsync(connection, SampleNoteTests.Note, Execute, "k-1", SampleNoteTests.Hello);

        AssertRefusedWith50600(result);
        Assert.Equal(before, await SnapshotAsync(connection));
    }

    [Fact]
    public async Task QuerySpt_ReadsTheNote_WithoutTheRegisterBit_AndWritesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var id = await SampleNoteTests.ConfirmedNoteAsync(connection, "k-1");
        var before = await SnapshotAsync(connection);

        var result = await SptAsync(connection, Read, Execute, "k-2", $$"""{"transaction_id": {{id}}}""");

        Assert.Equal(0, result["p_status"]);
        using var note = JsonDocument.Parse((string)result["p_payload_out"]!);
        Assert.Equal("olá", note.RootElement.GetProperty("text").GetString());
        Assert.Equal(before, await SnapshotAsync(connection));
    }

    [Fact]
    public async Task PersistingSpt_RefusesConfirmAndCancelWithoutTheRegisterBit()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var id = await SampleNoteTests.ExecutedNoteAsync(connection, "k-1");
        var before = await SnapshotAsync(connection);

        var confirm = await SptAsync(connection, SampleNoteTests.Note, Confirm, "k-1", "{}", id);
        var cancel = await SptAsync(connection, SampleNoteTests.Note, Cancel, "k-1", "{}", id);

        AssertRefusedWith50600(confirm);
        AssertRefusedWith50600(cancel);
        Assert.Equal(before, await SnapshotAsync(connection));
    }

    private static void AssertRefusedWith50600(System.Collections.Generic.IReadOnlyDictionary<string, object?> result)
    {
        Assert.Equal(50600, result["p_status"]);
        using var error = JsonDocument.Parse((string)result["p_error"]!);
        Assert.Equal("Infrastructure", error.RootElement.GetProperty("type").GetString());
        Assert.Equal(50600, error.RootElement.GetProperty("code").GetInt32());
    }
}
