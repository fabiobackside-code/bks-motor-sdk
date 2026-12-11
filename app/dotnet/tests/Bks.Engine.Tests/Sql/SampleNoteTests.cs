using System.Text.Json;
using System.Threading.Tasks;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Sql.SqlRoutines;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class SampleNoteTests(PostgreSqlFixture fixture)
{
    public const string Note = "bks_sample.spt_sample_note";
    public const string Hello = """{"text": "olá"}""";

    private const short ValidateExecuteRegister = Validate | Execute | Register;

    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task ExecuteThenConfirm_WritesTheNote_TheLogAndTheKey()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await WriteKeyAsync(connection, "k-1", 1);

        var executed = await SptAsync(connection, Note, ValidateExecuteRegister, "k-1", Hello);

        Assert.Equal(0, executed["p_status"]);
        var id = Assert.IsType<long>(executed["p_transaction_id"]);
        Assert.Equal("olá|f|P", await NoteAndLogAsync(connection, id));

        var confirmed = await SptAsync(connection, Note, ConfirmRegister, "k-1", "{}", id);

        Assert.Equal(0, confirmed["p_status"]);
        Assert.Equal("olá|t|C", await NoteAndLogAsync(connection, id));
        Assert.Equal(2, await KeyStatusAsync(connection, "k-1"));
    }

    [Fact]
    public async Task Cancel_RemovesTheNote_MarksTheLog_AndConcludesTheKeyWithError()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var id = await ExecutedNoteAsync(connection, "k-1");

        var cancelled = await SptAsync(connection, Note, CancelRegister, "k-1", "{}", id);

        Assert.Equal(0, cancelled["p_status"]);
        Assert.Equal(0L, await SqlTestKit.ScalarAsync<long>(connection, $"SELECT count(*) FROM bks_sample.note WHERE transaction_id = {id}"));
        Assert.Equal("P|t", await SqlTestKit.ScalarAsync<string>(connection,
            $"SELECT status || '|' || (reversed_at IS NOT NULL)::text::char FROM bks.business_log WHERE transaction_id = {id}"));
        Assert.Equal(3, await KeyStatusAsync(connection, "k-1"));
    }

    [Fact]
    public async Task BusinessFailure_InsideTheBlock_WritesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await WriteKeyAsync(connection, "k-1", 1);
        var before = await SnapshotAsync(connection);

        var result = await SptAsync(connection, Note, ExecuteRegister, "k-1", """{"other": 1}""");

        Assert.NotEqual(0, result["p_status"]);
        Assert.Equal(before, await SnapshotAsync(connection));
    }

    [Fact]
    public async Task ValidateAlone_RefusesEmptyText_With60100()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var before = await SnapshotAsync(connection);

        var result = await SptAsync(connection, Note, Validate, "k-1", """{"text": ""}""");

        Assert.Equal(60100, result["p_status"]);
        using var error = JsonDocument.Parse((string)result["p_error"]!);
        Assert.Equal(60100, error.RootElement.GetProperty("code").GetInt32());
        Assert.Equal(before, await SnapshotAsync(connection));
    }

    [Fact]
    public async Task ValidateWithExecute_ValidatesFirst_AndWrites()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await WriteKeyAsync(connection, "k-1", 1);

        var result = await SptAsync(connection, Note, ValidateExecuteRegister, "k-1", Hello);

        Assert.Equal(0, result["p_status"]);
        Assert.Equal(1L, await SqlTestKit.ScalarAsync<long>(connection, "SELECT count(*) FROM bks_sample.note"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(Register)]
    public async Task ActionWithoutTransition_IsANoOp(short action)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var before = await SnapshotAsync(connection);

        var result = await SptAsync(connection, Note, action, "k-1", Hello);

        Assert.Equal(0, result["p_status"]);
        Assert.Equal(before, await SnapshotAsync(connection));
    }

    [Fact]
    public async Task ValidateAlone_WithValidText_PassesAndWritesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var before = await SnapshotAsync(connection);

        var result = await SptAsync(connection, Note, Validate, "k-1", Hello);

        Assert.Equal(0, result["p_status"]);
        Assert.Equal(before, await SnapshotAsync(connection));
    }

    [Theory]
    [InlineData("""{"compensation": true, "error": {"type": "Business", "code": 62905, "message": "m", "source": "s"}}""", 62905)]
    [InlineData("""{"compensation": true}""", 60999)]
    public async Task Cancel_ConcludesTheKey_WithThePayloadError_WhenPresent(string payload, int code)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var id = await ExecutedNoteAsync(connection, "k-46");

        var cancelled = await SptAsync(connection, Note, CancelRegister, "k-46", payload, id);

        Assert.Equal(0, cancelled["p_status"]);
        Assert.Equal(3, await KeyStatusAsync(connection, "k-46"));
        Assert.Equal(code, await SqlTestKit.ScalarAsync<int>(connection,
            "SELECT (error ->> 'code')::int FROM bks.idempotency WHERE idempotency_key = 'k-46'"));
    }

    [Fact]
    public async Task CancelOfTheConfirmed_RemovesTheNote_MarksTheConfirmedRow_AndFailsTheKey()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        var id = await ConfirmedNoteAsync(connection, "c-10");

        var cancelled = await SptAsync(connection, Note, CancelRegister, "c-10", SptConfirmedCancelTests.Errors, id,
            expectedStatus: "Confirmed", targetStatus: "Reversed");

        Assert.Equal(0, cancelled["p_status"]);
        Assert.Equal(0L, await SqlTestKit.ScalarAsync<long>(connection, $"SELECT count(*) FROM bks_sample.note WHERE transaction_id = {id}"));
        Assert.True(await SqlTestKit.ScalarAsync<bool>(connection,
            $"SELECT status = 'C' AND reversed_at IS NOT NULL FROM bks.business_log WHERE transaction_id = {id}"));
        Assert.Equal(3, await KeyStatusAsync(connection, "c-10"));
    }

    /// <summary>Uma nota executada com a chave no estado 1, ainda não confirmada.</summary>
    public static async Task<long> ExecutedNoteAsync(NpgsqlConnection connection, string key)
    {
        await WriteKeyAsync(connection, key, 1);
        var executed = await SptAsync(connection, Note, ValidateExecuteRegister, key, Hello);
        return (long)executed["p_transaction_id"]!;
    }

    /// <summary>Uma nota executada e confirmada, com a chave concluída.</summary>
    public static async Task<long> ConfirmedNoteAsync(NpgsqlConnection connection, string key)
    {
        var id = await ExecutedNoteAsync(connection, key);
        await SptAsync(connection, Note, ConfirmRegister, key, "{}", id);
        return id;
    }

    private static Task<string> NoteAndLogAsync(NpgsqlConnection connection, long id) =>
        SqlTestKit.ScalarAsync<string>(connection, $"""
            SELECT n.text || '|' || n.confirmed::text::char || '|' || l.status
            FROM bks_sample.note AS n JOIN bks.business_log AS l
              ON l.tenant_id = n.tenant_id AND l.transaction_id = n.transaction_id
            WHERE n.transaction_id = {id}
            """);

    private static Task<int> KeyStatusAsync(NpgsqlConnection connection, string key) =>
        SqlTestKit.ScalarAsync<int>(connection, $"SELECT status FROM bks.idempotency WHERE idempotency_key = '{key}'");
}
