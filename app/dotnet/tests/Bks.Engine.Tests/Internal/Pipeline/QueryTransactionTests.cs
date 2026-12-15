using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class QueryTransactionTests(PostgreSqlFixture fixture)
{
    private readonly EndToEndTestKit _kit = new(fixture);

    [Fact]
    public async Task ReadWithoutLog_HasNoTransactionId()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var created = await CreatedNoteAsync(engine, "k-16-read");

        var result = await ReadAsync(engine, created, null);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Null(result.TransactionSeqLogId);
    }

    [Fact]
    public async Task NoteActionThatDoesNotCallTheSpt_Returns50201_WithoutLog()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-33", NoCall);

        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, 50201);
        Assert.Equal(0L, await CountAsync(database, "bks.business_log"));
    }

    [Fact]
    public async Task ReadActionThatDoesNotCallTheSpt_Returns50201_WithoutLog()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var created = await CreatedNoteAsync(engine, "k-33-note");

        var result = await ReadAsync(engine, created, null, ReadNoCall);

        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, 50201);
        Assert.Equal(1L, await CountAsync(database, "bks.business_log"));
    }

    [Fact]
    public async Task Query_RunsAsACompleteTransaction_WithoutLogNorKey()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var created = await CreatedNoteAsync(engine, "k-37");
        var before = await LogAndKeyAsync(database);
        _kit.Calls.Clear();

        var result = await ReadAsync(engine, created, null);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal("olá", result.Value!.Text);
        Assert.Null(result.TransactionSeqLogId);
        Assert.Equal([1, 2, 4], _kit.Calls.Masks);
        Assert.Equal(0, _kit.Calls.KeyCalls);
        Assert.Equal(before, await LogAndKeyAsync(database));
    }

    [Fact]
    public async Task PersistingSptWithoutLog_Returns50600_AndWritesNothing()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", null, NoLog);

        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, 50600);
        Assert.DoesNotContain(8, _kit.Calls.Masks);
        Assert.Equal(0L, await CountAsync(database, "bks_sample.note"));
        Assert.Equal("0,0", await LogAndKeyAsync(database));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("k-e2")]
    public async Task KeyOnACodeWithoutIdempotency_IsPassedAsNull_AndTheKeyPortIsNotCalled(string? key)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var created = await CreatedNoteAsync(engine, "k-e2-note");
        _kit.Calls.Clear();

        var result = await ReadAsync(engine, created, key);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal(0, _kit.Calls.KeyCalls);
        Assert.All(_kit.Calls.Spt, call => Assert.Null(call.Context.IdempotencyKey));
    }

    [Fact]
    public async Task ResendOnACodeWithoutIdempotency_RunsBothTimes()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var created = await CreatedNoteAsync(engine, "k-e19-note");

        var first = await ReadAsync(engine, created, "k-e19");
        var second = await ReadAsync(engine, created, "k-e19");

        Assert.True(first.IsSuccess, Errors(first));
        Assert.True(second.IsSuccess, Errors(second));
        Assert.Equal(0L, await CountAsync(database, "bks.idempotency", "idempotency_key = 'k-e19'"));
    }

    private static async Task<long> CreatedNoteAsync(ServiceProvider engine, string key)
    {
        var created = await NoteAsync(engine, "olá", key);
        Assert.True(created.IsSuccess, Errors(created));
        return created.TransactionSeqLogId!.Value;
    }

    private static Task<string> LogAndKeyAsync(NpgsqlConnection database) =>
        SqlTestKit.ScalarAsync<string>(database,
            "SELECT concat_ws(',', (SELECT count(*) FROM bks.business_log), (SELECT count(*) FROM bks.idempotency))");
}
