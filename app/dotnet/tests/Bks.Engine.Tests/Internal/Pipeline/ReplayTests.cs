using System.Threading.Tasks;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class ReplayTests(PostgreSqlFixture fixture)
{
    private readonly EndToEndTestKit _kit = new(fixture);

    [Fact]
    public async Task ConcludedWithSuccess_ReplaysTheSameResult_WithoutCallingTheSptNorWriting()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var first = await NoteAsync(engine, "olá", "k-r01");
        Assert.True(first.IsSuccess, Errors(first));
        var before = await SnapshotAsync(database);
        var calls = _kit.Calls.Spt.Count;

        var replay = await NoteAsync(engine, "olá", "k-r01");

        Assert.True(replay.IsSuccess, Errors(replay));
        Assert.Equal(first.Value, replay.Value);
        Assert.Equal(first.TransactionSeqLogId, replay.TransactionSeqLogId);
        Assert.Equal(before, await SnapshotAsync(database));
        Assert.Equal(calls, _kit.Calls.Spt.Count);
    }

    [Theory]
    [InlineData(ExecuteFails, "k-r02-business")]
    [InlineData(RefusingRule, "k-r02-rule")]
    [InlineData(MissingSpt, "k-r02-infrastructure")]
    public async Task ConcludedWithError_ReplaysTheSameErrors(string code, string key)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var first = await NoteAsync(engine, "olá", key, code);
        Assert.False(first.IsSuccess);
        var before = await SnapshotAsync(database);
        var calls = _kit.Calls.Spt.Count;

        var replay = await NoteAsync(engine, "olá", key, code);

        Assert.Equal(first.Errors, replay.Errors);
        Assert.Equal(first.TransactionSeqLogId, replay.TransactionSeqLogId);
        Assert.Equal(before, await SnapshotAsync(database));
        Assert.Equal(calls, _kit.Calls.Spt.Count);
    }

    [Fact]
    public async Task Compensated_ReplaysTheCauseRecordedInTheCancel()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var first = await NoteAsync(engine, "olá", "k-r03", ThrowsAfterExecute);
        Assert.Equal(BksErrorCodes.UnexpectedExecutionFailure, first.Errors[0].Code);

        var replay = await NoteAsync(engine, "olá", "k-r03", ThrowsAfterExecute);

        Assert.Equal(first.Errors, replay.Errors);
        Assert.Equal(first.TransactionSeqLogId, replay.TransactionSeqLogId);
    }

    [Fact]
    public async Task AwaitingDecision_ReplaysTheRecordedOutput_AndChangesNothing()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await WriteKeyAsync(database, "k-r05", 4, transactionId: 9001, rawData: """{"transaction_id": 9001}""");
        var before = await SnapshotAsync(database);
        var calls = _kit.Calls.Spt.Count;

        var result = await NoteAsync(engine, "olá", "k-r05");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal(new Created(9001), result.Value);
        Assert.Equal(9001L, result.TransactionSeqLogId);
        Assert.Equal(before, await SnapshotAsync(database));
        Assert.Equal(calls, _kit.Calls.Spt.Count);
    }

    [Fact]
    public async Task InProgress_Returns40010()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await WriteKeyAsync(database, "k-r04", 1);

        var result = await NoteAsync(engine, "olá", "k-r04");

        PipelineTestKit.AssertFailure(result, BksErrorType.Contract, BksErrorCodes.ExecutionInProgress);
        Assert.Equal("1,", await KeyStateAsync(database, "k-r04"));
    }

    [Fact]
    public async Task RawDataOutsideTheOutputType_Returns50106()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await WriteKeyAsync(database, "k-r07", 2, transactionId: 9002, rawData: "\"não é objeto\"");

        var result = await NoteAsync(engine, "olá", "k-r07");

        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, BksErrorCodes.SptReplyOutOfContract);
    }

    [Fact]
    public async Task ErrorWithoutOrigin_IsRecomposedWithEngine()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await WriteKeyAsync(database, "k-r08", 3,
            error: """{"type": "Business", "code": 62901, "message": "recusada", "source": "spt_sample_note"}""");

        var result = await NoteAsync(engine, "olá", "k-r08");

        var only = Assert.Single(result.Errors);
        Assert.Equal(BksErrorType.Business, only.Type);
        Assert.Equal(BksErrorOrigin.Engine, only.Origin);
        Assert.Equal(62901, only.Code);
        Assert.Equal("recusada", only.Message);
        Assert.Equal("spt_sample_note", only.Source);
    }

    [Fact]
    public async Task KeyOfAnotherCode_Returns40008_WithoutCallingTheSpt()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        Assert.True((await NoteAsync(engine, "olá", "k-r10")).IsSuccess);
        var before = await SnapshotAsync(database);
        var calls = _kit.Calls.Spt.Count;

        var result = await NoteAsync(engine, "olá", "k-r10", OtherCode);

        PipelineTestKit.AssertFailure(result, BksErrorType.Contract, BksErrorCodes.IdempotencyKeyAlreadyRegistered);
        Assert.Equal(before, await SnapshotAsync(database));
        Assert.Equal(calls, _kit.Calls.Spt.Count);
    }

    [Fact]
    public async Task InProgressKeyOfAnotherCode_Returns40008()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await WriteKeyAsync(database, "k-r10b", 1);

        var result = await NoteAsync(engine, "olá", "k-r10b", OtherCode);

        PipelineTestKit.AssertFailure(result, BksErrorType.Contract, BksErrorCodes.IdempotencyKeyAlreadyRegistered);
    }

    [Fact]
    public async Task ReplayWithAnotherInput_ReturnsTheFirstResult()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var first = await NoteAsync(engine, "olá", "k-re1");

        var replay = await NoteAsync(engine, "outro texto", "k-re1");

        Assert.Equal(first.Value, replay.Value);
        Assert.Equal(1L, await CountAsync(database, "bks_sample.note"));
    }

    [Fact]
    public async Task ReplayByAnotherUserOfTheSameChannel_ReturnsTheFirstResult()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var first = await NoteAsync(engine, "olá", "k-re2");

        var replay = await RunAsync<NoteText, Created>(
            engine, Note, new NoteText("olá"), "k-re2", new BksRequestHeader("dev-2", "wallet", "u-2", null, null, null));

        Assert.True(replay.IsSuccess, Errors(replay));
        Assert.Equal(first.Value, replay.Value);
    }

    [Fact]
    public async Task SameKeyInAnotherChannel_RunsAsANewCall()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var first = await NoteAsync(engine, "olá", "k-re3");

        var other = await RunAsync<NoteText, Created>(
            engine, Note, new NoteText("olá"), "k-re3", new BksRequestHeader("dev-1", "clinic", "u-1", null, null, null));

        Assert.True(other.IsSuccess, Errors(other));
        Assert.NotEqual(first.TransactionSeqLogId, other.TransactionSeqLogId);
        Assert.Equal(2L, await CountAsync(database, "bks_sample.note"));
    }

    [Fact]
    public async Task QueryWithoutKey_RunsEveryTime()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var created = await NoteAsync(engine, "olá", "k-re6");
        var calls = _kit.Calls.Spt.Count;

        await ReadAsync(engine, created.TransactionSeqLogId!.Value, null);
        await ReadAsync(engine, created.TransactionSeqLogId!.Value, null);

        Assert.True(_kit.Calls.Spt.Count >= calls + 2);
    }
}
