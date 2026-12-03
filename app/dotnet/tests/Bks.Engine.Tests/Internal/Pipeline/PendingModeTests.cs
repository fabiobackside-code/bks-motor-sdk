using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sessions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class PendingModeTests(PostgreSqlFixture fixture) : IDisposable
{
    private const string KeyWriteFailure = "falha-programada-da-chave-em-4";

    private readonly EndToEndTestKit _kit = new(fixture);
    private readonly CacheScript _cache = new();
    private readonly EngineSpans _spans = new();

    [Fact]
    public async Task PendingExecution_ReturnsTheExecuteOutput_AndStopsBeforeTheConfirm()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await PendingAsync(engine, "olá", "p-01");

        Assert.True(result.IsSuccess, Errors(result));
        var id = Assert.IsType<long>(result.TransactionId);
        Assert.Equal(new Created(id), result.Value);
        Assert.Equal("P,-", await LogStateAsync(database, id));
        Assert.Equal(0L, await CountAsync(database, "bks.business_log", $"transaction_id = {id} AND info_confirm IS NOT NULL"));
        Assert.DoesNotContain(_kit.Calls.Masks, mask => (mask & (int)BksAction.Confirm) != 0);
    }

    [Fact]
    public async Task PendingKey_AwaitsTheDecision_AndTheReplayReturnsTheRecordedOutput()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var first = await PendingAsync(engine, "olá", "p-02");
        Assert.True(first.IsSuccess, Errors(first));
        var id = first.TransactionId!.Value;

        Assert.Equal("4,", await KeyStateAsync(database, "p-02"));
        Assert.True(await SqlTestKit.ScalarAsync<bool>(database, $"""
            SELECT transaction_id = {id} AND raw_data = jsonb_build_object('transaction_id', {id})
              FROM bks.idempotency WHERE idempotency_key = 'p-02'
            """));
        var before = await SnapshotAsync(database);
        var calls = _kit.Calls.Spt.Count;

        var replay = await PendingAsync(engine, "olá", "p-02");
        var completeReplay = await NoteAsync(engine, "olá", "p-02");

        Assert.True(replay.IsSuccess, Errors(replay));
        Assert.Equal(first.Value, replay.Value);
        Assert.Equal(id, replay.TransactionId);
        Assert.True(completeReplay.IsSuccess, Errors(completeReplay));
        Assert.Equal(first.Value, completeReplay.Value);
        Assert.Equal(id, completeReplay.TransactionId);
        Assert.Equal(before, await SnapshotAsync(database));
        Assert.Equal(calls, _kit.Calls.Spt.Count);
    }

    [Fact]
    public async Task PendingWithoutIdempotency_RunsEveryTime_WithoutAKey()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var first = await PendingAsync(engine, "olá", null, NoKey);
        var second = await PendingAsync(engine, "olá", null, NoKey);

        Assert.True(first.IsSuccess, Errors(first));
        Assert.True(second.IsSuccess, Errors(second));
        Assert.NotEqual(first.TransactionId, second.TransactionId);
        Assert.Equal("P,-", await LogStateAsync(database, first.TransactionId));
        Assert.Equal("P,-", await LogStateAsync(database, second.TransactionId));
        Assert.Equal(2L, await CountAsync(database, "bks.business_log",
            $"transaction_id IN ({first.TransactionId}, {second.TransactionId}) AND idempotency_key IS NULL"));
        Assert.Equal(0L, await CountAsync(database, "bks.idempotency"));
    }

    [Fact]
    public async Task PendingOfACodeWithoutLog_Refuses40011_WithoutCallingTheSpt()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await PendingAsync<NoteId, ReadNote>(engine, Read, new NoteId(1), null);

        PipelineTestKit.AssertFailure(result, BksErrorType.Contract, BksErrorCodes.PendingModeRequiresLog);
        Assert.Empty(_kit.Calls.Spt);
    }

    [Fact]
    public async Task FailureAfterTheExecute_Compensates_AndConcludesTheKeyWithTheError()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await PendingAsync(engine, "olá", "p-05", ThrowsAfterExecute);

        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, BksErrorCodes.UnexpectedExecutionFailure);
        Assert.Equal("P,R", await LogStateAsync(database, result.TransactionId));
        Assert.Equal(1L, await CountAsync(database, "bks.business_log", $"transaction_id = {result.TransactionId} AND info_cancel IS NOT NULL"));
        Assert.StartsWith("3,", await KeyStateAsync(database, "p-05"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FailureWritingTheAwaitingKey_KeepsTheSuccess_AndGoesToTheSpanWithoutTheMessage()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await RefuseTheAwaitingKeyAsync(database);
        using var engine = _kit.Engine(database);

        var result = await PendingAsync(engine, "olá", "p-06");

        Assert.True(result.IsSuccess, Errors(result));
        var id = Assert.IsType<long>(result.TransactionId);
        Assert.Equal(new Created(id), result.Value);
        Assert.Equal("P,-", await LogStateAsync(database, id));
        Assert.Equal("1,", await KeyStateAsync(database, "p-06"));
        var span = _spans.LastKeyCheck("p-06");
        Assert.Contains(span.Events, item => item.Name == BksDiagnostics.ErrorEventName);
        Assert.DoesNotContain(_spans.Texts(), text => text.Contains(KeyWriteFailure, StringComparison.Ordinal));
    }

    [Fact]
    public async Task Cache_DoesNotKeepThePending_AndTheReplayGoesToTheDatabase()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database, configure: services => services
            .AddBksIdempotencyCache<TestIdempotencyCache>(false)
            .AddSingleton(_cache));
        var first = await PendingAsync(engine, "olá", "p-07");
        Assert.True(first.IsSuccess, Errors(first));
        var finds = _cache.Finds;

        var replay = await PendingAsync(engine, "olá", "p-07");

        Assert.True(replay.IsSuccess, Errors(replay));
        Assert.Equal(first.TransactionId, replay.TransactionId);
        Assert.True(_cache.Finds > finds);
        Assert.Equal(BksDiagnostics.IdempotencyCacheMiss, _spans.LastKeyCheck("p-07").GetTagItem(BksDiagnostics.IdempotencyCacheOutcomeTag));
        Assert.Empty(_cache.Entries);
    }

    public void Dispose() => _spans.Dispose();

    /// <summary>Roda a nota pela rota pendente.</summary>
    internal static Task<BksResult<Created>> PendingAsync(ServiceProvider engine, string text, string? key, string code = Note) =>
        PendingAsync<NoteText, Created>(engine, code, new NoteText(text), key);

    /// <summary>Abre uma sessão da convenção e chama <c>ExecutePendingAsync</c>; falha o teste quando a rota não existe.</summary>
    internal static async Task<BksResult<TOut>> PendingAsync<TIn, TOut>(ServiceProvider engine, string code, TIn input, string? key)
    {
        var route = typeof(IBksSession).GetMethod("ExecutePendingAsync");
        Assert.True(route is not null, "IBksSession.ExecutePendingAsync ausente");
        var opened = await SessionTestKit.OpenAsync(engine, null);
        Assert.True(opened.IsSuccess, string.Join("; ", opened.Errors.Select(error => $"{error.Code} {error.Message}")));
        await using var session = opened.Value!;
        var call = route!.MakeGenericMethod(typeof(TIn), typeof(TOut));
        return await (Task<BksResult<TOut>>)call.Invoke(session, [code, input, key, TestContext.Current.CancellationToken])!;
    }

    private static Task RefuseTheAwaitingKeyAsync(NpgsqlConnection database) =>
        SqlTestKit.ExecuteAsync(database, $"""
            CREATE FUNCTION bks.trg_test_refuse_awaiting() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF NEW.status = 4 THEN
                    RAISE EXCEPTION '{KeyWriteFailure}';
                END IF;
                RETURN NEW;
            END;
            $$;
            CREATE TRIGGER trg_test_refuse_awaiting BEFORE INSERT OR UPDATE ON bks.idempotency
                FOR EACH ROW EXECUTE FUNCTION bks.trg_test_refuse_awaiting();
            """);

    /// <summary>Os spans do motor, guardados por um listener que tolera as suítes em paralelo.</summary>
    private sealed class EngineSpans : IDisposable
    {
        private readonly ConcurrentQueue<Activity> _stopped = new();
        private readonly ActivityListener _listener;

        public EngineSpans()
        {
            _listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == BksDiagnostics.SourceName,
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = _stopped.Enqueue,
            };
            ActivitySource.AddActivityListener(_listener);
        }

        public Activity LastKeyCheck(string key) => _stopped.LastOrDefault(span =>
            span.OperationName == BksDiagnostics.IdempotencyCheckSpanName && Equals(span.GetTagItem(BksDiagnostics.IdempotencyKeyTag), key))
            ?? throw new InvalidOperationException($"sem span da chave {key}");

        public string[] Texts() => [.. _stopped.SelectMany(span =>
            new[] { span.DisplayName, span.StatusDescription ?? string.Empty }
                .Concat(span.TagObjects.Select(tag => $"{tag.Key}={tag.Value}"))
                .Concat(span.Events.SelectMany(item => item.Tags.Select(tag => $"{item.Name}:{tag.Key}={tag.Value}"))))];

        public void Dispose() => _listener.Dispose();
    }
}
