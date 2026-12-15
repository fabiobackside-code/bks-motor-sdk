using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sql;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class HappyPathTests(PostgreSqlFixture fixture)
{
    private const string CountedSchema = """
        {
          "$schema": "http://json-schema.org/draft-07/schema#",
          "type": "object",
          "properties": { "text": { "type": "string", "minLength": 1 }, "count": { "type": "integer", "minimum": 0 } },
          "required": ["text", "count"]
        }
        """;

    private readonly EndToEndTestKit _kit = new(fixture);

    [Fact]
    public async Task TrustedHost_RunsTheNote()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-10");

        Assert.True(result.IsSuccess, Errors(result));
    }

    [Fact]
    public async Task Result_CarriesTheTransactionIdOfTheLogRow()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-16");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.NotNull(result.TransactionSeqLogId);
        Assert.Equal(result.TransactionSeqLogId, await SqlTestKit.ScalarAsync<long>(database,
            "SELECT transaction_id FROM bks.business_log WHERE idempotency_key = 'k-16'"));
    }

    [Fact]
    public async Task PayloadOutOfTheContract_ReturnsOne40005PerViolation_AndWritesNothing()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await ReplaceSchemaAsync(database, Counted, CountedSchema);
        using var engine = _kit.Engine(database);
        var before = await RowsAsync(database);

        var result = await NoteAsync(engine, "", "k-19", Counted);

        Assert.True(result.Errors.Count == 3, Errors(result));
        Assert.All(result.Errors.Take(2), error =>
        {
            Assert.Equal(BksErrorType.Contract, error.Type);
            Assert.Equal(40005, error.Code);
        });
        Assert.Equal(BksErrorType.Business, result.Errors[2].Type);
        Assert.Equal(60999, result.Errors[2].Code);
        Assert.Equal(before, await RowsAsync(database));
    }

    [Fact]
    public async Task UnreadableSchema_Returns50102()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await ReplaceSchemaAsync(database, Note, "\"{ não é json\"");
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-21");

        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, 50102);
    }

    [Fact]
    public async Task KeyIsPending_BeforeTheExecute()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await RunAsync<NoteText, KeyStatus>(engine, ReadsKey, new NoteText("olá"), "k-23");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal(1, result.Value!.Status);
    }

    [Fact]
    public async Task KeyAlreadyConcluded_ReplaysTheFirstSuccess_AndLeavesEverythingAsItWas()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var first = await NoteAsync(engine, "olá", "k-24");
        Assert.True(first.IsSuccess, Errors(first));
        var before = await RowsAsync(database);

        var result = await NoteAsync(engine, "olá", "k-24");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal(first.Value, result.Value);
        Assert.Equal(first.TransactionSeqLogId, result.TransactionSeqLogId);
        Assert.Equal(before, await RowsAsync(database));
        Assert.Equal(2, await KeyStatusAsync(database, "k-24"));
    }

    [Fact]
    public async Task HappyPath_ConfirmsTheLog_AndCompletesTheKey()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-25");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.True(await SqlTestKit.ScalarAsync<bool>(database, $"""
            SELECT status = 'C' AND reversed_at IS NULL AND info_execute IS NOT NULL AND info_confirm IS NOT NULL
                   AND idempotency_key = 'k-25'
              FROM bks.business_log WHERE transaction_id = {result.TransactionSeqLogId}
            """));
        Assert.Equal(2, await KeyStatusAsync(database, "k-25"));
        Assert.Equal("1,2", await TrailAsync(database, "k-25"));
    }

    [Theory]
    [InlineData(RefusingRule, "olá", 62901)]
    [InlineData(Note, "", 60100)]
    [InlineData(ExecuteFails, "olá", 62902)]
    public async Task FailureBeforeTheExecuteCommit_FailsTheKey_WithoutLogNorCancel(string code, string text, int error)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var key = $"k-27-{error}";

        var result = await NoteAsync(engine, text, key, code);

        var only = Assert.Single(result.Errors);
        Assert.Equal(BksErrorType.Business, only.Type);
        Assert.Equal(error, only.Code);
        Assert.Equal(0L, await CountAsync(database, "bks.business_log"));
        Assert.Equal(3, await KeyStatusAsync(database, key));
        Assert.Equal(error, await KeyErrorAsync(database, key));
        Assert.DoesNotContain(24, _kit.Calls.Masks);
    }

    [Fact]
    public async Task BlankKey_WithIdempotency_Returns40007()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "   ");

        PipelineTestKit.AssertFailure(result, BksErrorType.Contract, 40007);
        Assert.Equal(0L, await CountAsync(database, "bks.idempotency"));
    }

    [Fact]
    public async Task MissingChannel_WritesTheLogAndTheKeyWithAnEmptyChannel()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var header = new BksRequestHeader("dev-1", null, "u-1", null, null, null);

        var result = await RunAsync<NoteText, Created>(engine, Note, new NoteText("olá"), "k-e3", header);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal(1L, await CountAsync(database, "bks.business_log", "idempotency_key = 'k-e3' AND channel = ''"));
        Assert.Equal(1L, await CountAsync(database, "bks.idempotency", "idempotency_key = 'k-e3' AND channel = ''"));
    }

    [Fact]
    public async Task LargePayload_IsWrittenAndReturnedWhole()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var text = new string('a', 1024 * 1024);

        var created = await NoteAsync(engine, text, "k-e12");
        Assert.True(created.IsSuccess, Errors(created));
        var read = await ReadAsync(engine, created.TransactionSeqLogId!.Value, null);

        Assert.True(read.IsSuccess, Errors(read));
        Assert.Equal(text, read.Value!.Text);
    }

    [Fact]
    public async Task BusinessRefusalOfTheSpt_DoesNotGetTheDefaultBusiness()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "", "k-e15");

        Assert.Equal(60100, Assert.Single(result.Errors).Code);
    }

    [Fact]
    public async Task LogWithoutIdempotency_ConfirmsTwice_WithNullKeys()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var first = await NoteAsync(engine, "olá", null, NoKey);
        var second = await NoteAsync(engine, "olá", null, NoKey);

        Assert.True(first.IsSuccess, Errors(first));
        Assert.True(second.IsSuccess, Errors(second));
        Assert.NotEqual(first.TransactionSeqLogId, second.TransactionSeqLogId);
        Assert.Equal(2L, await CountAsync(database, "bks.business_log",
            "status = 'C' AND reversed_at IS NULL AND idempotency_key IS NULL"));
        Assert.Equal(0L, await CountAsync(database, "bks.idempotency"));
    }

    private static Task<string> RowsAsync(NpgsqlConnection database) =>
        SqlTestKit.ScalarAsync<string>(database, """
            SELECT concat_ws(',', (SELECT count(*) FROM bks_sample.note), (SELECT count(*) FROM bks.business_log),
                                  (SELECT count(*) FROM bks.idempotency), (SELECT count(*) FROM bks.idempotency_attempt))
            """);

    private static Task<int> KeyStatusAsync(NpgsqlConnection database, string key) =>
        SqlTestKit.ScalarAsync<int>(database, $"SELECT status FROM bks.idempotency WHERE idempotency_key = '{key}'");

    private static Task<int> KeyErrorAsync(NpgsqlConnection database, string key) =>
        SqlTestKit.ScalarAsync<int>(database, $"SELECT (error ->> 'code')::int FROM bks.idempotency WHERE idempotency_key = '{key}'");

    private static Task<string> TrailAsync(NpgsqlConnection database, string key) =>
        SqlTestKit.ScalarAsync<string>(database, $"""
            SELECT string_agg(status::text, ',' ORDER BY sequence) FROM bks.idempotency_attempt WHERE idempotency_key = '{key}'
            """);
}
