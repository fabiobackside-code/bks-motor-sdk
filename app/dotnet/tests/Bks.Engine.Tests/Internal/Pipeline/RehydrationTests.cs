using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.DecisionTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class RehydrationTests(PostgreSqlFixture fixture)
{
    private readonly EndToEndTestKit _kit = new(fixture);

    [Fact]
    public async Task WithoutRehydrate_CreateReceivesTheDecisionSeed_AndTheRecordedInput()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, Created_, "p-17");

        var result = await DecideAsync(engine, Confirm, id, "p-17", Created_);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal(1, _kit.Decision.CreateCalls);
        var seed = Assert.IsType<BksEnvelopeSeed>(_kit.Decision.CreateSeed);
        Assert.Equal(id, seed.Context.TransactionSeqLogId);
        Assert.Equal(BksExecutionMode.ConfirmPending, seed.Context.Mode);
        Assert.Equal(new NoteText("olá"), _kit.Decision.CreateInput);
    }

    [Fact]
    public async Task WithRehydrate_ItReceivesTheSeedAndWhatTheExecuteRecorded_AndCreateIsNotCalled()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var id = await PendingIdAsync(engine, Rehydrated, "p-18");

        var result = await DecideAsync(engine, Cancel, id, "p-18", Rehydrated);

        Assert.True(result.IsSuccess, Errors(result));
        var seed = Assert.IsType<BksEnvelopeSeed>(_kit.Decision.RehydrateSeed);
        Assert.Equal(id, seed.Context.TransactionSeqLogId);
        Assert.Equal(BksExecutionMode.CancelPending, seed.Context.Mode);
        Assert.Equal(new NoteText("olá"), _kit.Decision.RecordedInput);
        Assert.Equal(new Created(id), _kit.Decision.RecordedOutput);
        Assert.Equal(0, _kit.Decision.CreateCalls);
    }

    [Theory]
    [InlineData("null", BksErrorType.Business, BksErrorCodes.RehydrationReturnedNull)]
    [InlineData("throws", BksErrorType.Infrastructure, BksErrorCodes.UnexpectedExecutionFailure)]
    [InlineData("input", BksErrorType.Infrastructure, BksErrorCodes.UnexpectedExecutionFailure)]
    [InlineData("output", BksErrorType.Infrastructure, BksErrorCodes.SptReplyOutOfContract)]
    public async Task RefusedRehydration_DoesNotCallTheSpt(string failure, BksErrorType type, int code)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var transactionCode = failure is "null" or "throws" ? Rehydrated : Created_;
        var id = await PendingIdAsync(engine, transactionCode, "p-19");
        await BreakAsync(database, id, failure);
        _kit.Calls.Clear();

        var result = await DecideAsync(engine, Confirm, id, "p-19", transactionCode);

        Assert.False(result.IsSuccess);
        Assert.Equal(type, result.Errors[0].Type);
        Assert.Equal(code, result.Errors[0].Code);
        Assert.Empty(_kit.Calls.Spt);
        Assert.Equal("P,-", await LogStateAsync(database, id));
    }

    private Task BreakAsync(Npgsql.NpgsqlConnection database, long id, string failure)
    {
        switch (failure)
        {
            case "null":
                _kit.Decision.Answer = RehydrationAnswer.Null;
                return Task.CompletedTask;
            case "throws":
                _kit.Decision.Answer = RehydrationAnswer.Throws;
                return Task.CompletedTask;
            default:
                return SqlTestKit.ExecuteAsync(database, $"""
                    UPDATE bks.business_log SET info_execute = jsonb_set(info_execute, '{"{" + failure + "}"}', '"não é objeto"')
                     WHERE transaction_id = {id}
                    """);
        }
    }

    private async Task<long> PendingIdAsync(ServiceProvider engine, string code, string key)
    {
        var pending = await PendingAsync(engine, "olá", key, code);
        Assert.True(pending.IsSuccess, Errors(pending));
        _kit.Decision.Reset();
        return Assert.IsType<long>(pending.TransactionSeqLogId);
    }
}
