using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sql;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class CompensationTests(PostgreSqlFixture fixture)
{
    private const string RequiresReceipt = """{ "type": "object", "required": ["receipt"] }""";

    private const string ConfirmedAsText = """{ "type": "object", "properties": { "confirmed": { "type": "string" } } }""";

    private readonly EndToEndTestKit _kit = new(fixture);

    [Fact]
    public async Task ExecuteOutputOutOfTheSchema_Returns50107_AndCompensates()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await ReplaceOutputSchemaAsync(database, Note, RequiresReceipt);
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-22-execute");

        AssertFirst(result, BksErrorType.Infrastructure, 50107);
        Assert.NotNull(result.TransactionId);
        Assert.Equal("P,R", await LogStateAsync(database, result.TransactionId));
    }

    [Fact]
    public async Task ConfirmOutputOutOfTheSchema_Returns50107_WithoutCompensating()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await ReplaceOutputSchemaAsync(database, ConfirmOutput, ConfirmedAsText);
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-22-confirm", ConfirmOutput);

        AssertFirst(result, BksErrorType.Infrastructure, 50107);
        Assert.NotNull(result.TransactionId);
        Assert.Equal("C,-", await LogStateAsync(database, result.TransactionId));
        Assert.DoesNotContain(24, _kit.Calls.Masks);
    }

    [Fact]
    public async Task ExecutorRefusingAfterTheSpt_CompensatesAndFailsTheKeyWithItsError()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-29", Undo);

        AssertCancelAfterExecute(_kit.Calls.Masks, 18, 24);
        Assert.NotNull(result.TransactionId);
        Assert.Equal("P,R", await LogStateAsync(database, result.TransactionId));
        Assert.Equal(0L, await CountAsync(database, "bks_sample.note"));
        Assert.Equal("3,62903", await KeyStateAsync(database, "k-29"));
        AssertOnly(result, 62903);
    }

    [Fact]
    public async Task ConfirmRefusal_Compensates()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-30", ConfirmRefuses);

        Assert.Contains(24, _kit.Calls.Masks);
        Assert.Equal("3,62904", await KeyStateAsync(database, "k-30"));
        AssertFirst(result, BksErrorType.Business, 62904);
    }

    [Fact]
    public async Task FailingCancel_Returns50204AfterTheCause_AndLeavesTheKeyPending()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-31", CancelFails);

        Assert.True(result.Errors.Count >= 2, Errors(result));
        Assert.Equal((BksErrorType.Business, 62904), (result.Errors[0].Type, result.Errors[0].Code));
        Assert.Equal((BksErrorType.Infrastructure, 50204), (result.Errors[1].Type, result.Errors[1].Code));
        Assert.Equal("P,-", await LogStateAsync(database, result.TransactionId));
        Assert.Equal("1,", await KeyStateAsync(database, "k-31"));
    }

    [Fact]
    public async Task QueryRefusingAfterTheSpt_CompensatesWithMask8_WithoutLogNorKey()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var created = await NoteAsync(engine, "olá", "k-62");
        Assert.True(created.IsSuccess, Errors(created));
        var before = await LogAndKeyAsync(database);
        _kit.Calls.Clear();

        var result = await ReadAsync(engine, created.TransactionId!.Value, null, ReadUndo);

        AssertCancelAfterExecute(_kit.Calls.Masks, 2, 8);
        AssertOnly(result, 62903);
        Assert.Null(result.TransactionId);
        Assert.Equal(before, await LogAndKeyAsync(database));
    }

    private static void AssertFirst<T>(BksResult<T> result, BksErrorType type, int code)
    {
        Assert.False(result.IsSuccess);
        Assert.True(result.Errors[0].Type == type && result.Errors[0].Code == code, Errors(result));
    }

    private static void AssertOnly<T>(BksResult<T> result, int code)
    {
        Assert.True(result.Errors.Count == 1, Errors(result));
        Assert.Equal((BksErrorType.Business, code), (result.Errors[0].Type, result.Errors[0].Code));
    }

    private static Task<string> LogAndKeyAsync(NpgsqlConnection database) =>
        SqlTestKit.ScalarAsync<string>(database,
            "SELECT concat_ws(',', (SELECT count(*) FROM bks.business_log), (SELECT count(*) FROM bks.idempotency))");
}
