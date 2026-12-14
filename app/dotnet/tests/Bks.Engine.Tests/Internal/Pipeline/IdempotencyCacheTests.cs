using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class IdempotencyCacheTests(PostgreSqlFixture fixture) : IDisposable
{
    private readonly EndToEndTestKit _kit = new(fixture);
    private readonly CacheScript _cache = new();
    private readonly KeySpans _spans = new();

    [Fact]
    public async Task WarmedSuccess_IsReplayedByTheCache_WithoutReadingTheKey()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = Engine(database);
        var first = await NoteAsync(engine, "olá", "k-c12");
        _cache.Warm("k-c12", Note, BksIdempotencyEntry.Succeeded(first.TransactionSeqLogId, await RawDataAsync(database, "k-c12")));
        var keyCalls = _kit.Calls.KeyCalls;
        using var calls = new RecoverySpans();
        using var metrics = new MetricCapture();

        var replay = await NoteAsync(engine, "olá", "k-c12");

        Assert.True(replay.IsSuccess, Errors(replay));
        Assert.DoesNotContain(calls.Own, item => item.OperationName.StartsWith(BksDiagnostics.SptSpanPrefix, StringComparison.Ordinal));
        Assert.Equal(first.Value, replay.Value);
        Assert.Equal(first.TransactionSeqLogId, replay.TransactionSeqLogId);
        Assert.Equal(keyCalls, _kit.Calls.KeyCalls);
        var span = _spans.Last("k-c12");
        Assert.Equal(BksDiagnostics.IdempotencyCacheHit, span.GetTagItem(BksDiagnostics.IdempotencyCacheOutcomeTag));
        Assert.Equal(true, span.GetTagItem(BksDiagnostics.IdempotencyReplayTag));
        Assert.Equal(BksDiagnostics.IdempotencyOutcomeReplayed, span.GetTagItem(BksDiagnostics.IdempotencyOutcomeTag));
        var counted = Assert.Single(metrics.Of(BksDiagnostics.IdempotencyOutcomesName));
        Assert.Equal(BksDiagnostics.IdempotencyOutcomeReplayed, counted.Tags[BksDiagnostics.IdempotencyOutcomeTag]);
    }

    [Fact]
    public async Task WarmedError_IsReplayedByTheCache_AsTheFirstErrors()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = Engine(database);
        var first = await NoteAsync(engine, "olá", "k-c12b", ExecuteFails);
        _cache.Warm("k-c12b", ExecuteFails, BksIdempotencyEntry.Failed(first.TransactionSeqLogId, first.Errors[0]));
        var keyCalls = _kit.Calls.KeyCalls;

        var replay = await NoteAsync(engine, "olá", "k-c12b", ExecuteFails);

        Assert.Equal(first.Errors, replay.Errors);
        Assert.Equal(keyCalls, _kit.Calls.KeyCalls);
    }

    [Fact]
    public async Task EmptyCache_GoesToTheDatabase_AndTagsMiss()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = Engine(database);
        var first = await NoteAsync(engine, "olá", "k-c13");
        var firstSpan = _spans.Last("k-c13");

        var replay = await NoteAsync(engine, "olá", "k-c13");

        Assert.Equal(first.Value, replay.Value);
        Assert.Equal(first.TransactionSeqLogId, replay.TransactionSeqLogId);
        Assert.Equal(BksDiagnostics.IdempotencyCacheMiss, firstSpan.GetTagItem(BksDiagnostics.IdempotencyCacheOutcomeTag));
        Assert.Null(firstSpan.GetTagItem(BksDiagnostics.IdempotencyReplayTag));
        var span = _spans.Last("k-c13");
        Assert.Equal(BksDiagnostics.IdempotencyCacheMiss, span.GetTagItem(BksDiagnostics.IdempotencyCacheOutcomeTag));
        Assert.Equal(true, span.GetTagItem(BksDiagnostics.IdempotencyReplayTag));
    }

    [Theory]
    [InlineData(CacheMode.Down, "k-c14")]
    [InlineData(CacheMode.Throwing, "k-c14b")]
    public async Task NotCriticalCacheFailing_GoesToTheDatabase_WithoutTheMessageInTheSpan(CacheMode mode, string key)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = Engine(database);
        var first = await NoteAsync(engine, "olá", key);
        _cache.Mode = mode;
        using var metrics = new MetricCapture();

        var replay = await NoteAsync(engine, "olá", key);

        Assert.True(replay.IsSuccess, Errors(replay));
        Assert.Empty(Assert.Single(metrics.Of(BksDiagnostics.IdempotencyCacheFailuresName)).Tags);
        Assert.Equal(first.Value, replay.Value);
        var span = _spans.Last(key);
        Assert.Equal(BksDiagnostics.IdempotencyCacheFailed, span.GetTagItem(BksDiagnostics.IdempotencyCacheOutcomeTag));
        Assert.NotEmpty(span.Events);
        Assert.DoesNotContain(_spans.Texts(), text => text.Contains("segredo-do-cache", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(CacheMode.Down, "k-c15")]
    [InlineData(CacheMode.Throwing, "k-c15b")]
    public async Task CriticalCacheFailing_Returns50301_WithoutTouchingTheKeyNorTheSpt(CacheMode mode, string key)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = Engine(database, critical: true);
        _cache.Mode = mode;
        using var metrics = new MetricCapture();

        var result = await NoteAsync(engine, "olá", key);

        Assert.Empty(Assert.Single(metrics.Of(BksDiagnostics.IdempotencyCacheFailuresName)).Tags);
        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, BksErrorCodes.CriticalIdempotencyCacheFailed);
        Assert.Equal(BksErrorOrigin.Engine, result.Errors[0].Origin);
        Assert.Equal("none", await KeyStateAsync(database, key));
        Assert.Empty(_kit.Calls.Spt);
        Assert.DoesNotContain(_spans.Texts(), text => text.Contains("segredo-do-cache", StringComparison.Ordinal));
    }

    [Fact]
    public async Task CallCancelledInsideTheCache_IsRethrown()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = Engine(database, critical: true);
        _cache.Mode = CacheMode.Waiting;
        using var call = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => NoteAsync(engine, "olá", "k-c16", ct: call.Token));
        Assert.Equal("none", await KeyStateAsync(database, "k-c16"));
    }

    [Fact]
    public async Task InProgressKey_IsAnsweredByTheDatabase()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = Engine(database);
        await WriteKeyAsync(database, "k-c17", 1);

        var result = await NoteAsync(engine, "olá", "k-c17");

        PipelineTestKit.AssertFailure(result, BksErrorType.Contract, BksErrorCodes.ExecutionInProgress);
        Assert.Equal(1, _cache.Finds);
    }

    [Fact]
    public async Task CodesWithoutKey_DoNotConsultTheCache()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = Engine(database);
        var created = await NoteAsync(engine, "olá", "k-c20", NoKey);
        await ReadAsync(engine, created.TransactionSeqLogId!.Value, null);

        Assert.True(created.IsSuccess, Errors(created));
        Assert.Equal(0, _cache.Finds);
        Assert.Null(_spans.LastOrDefault("k-c20"));
    }

    [Fact]
    public async Task WarmedEntryWithAnotherTransactionId_IsWhatTheCacheSays()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = Engine(database);
        var first = await NoteAsync(engine, "olá", "k-ce4");
        _cache.Warm("k-ce4", Note, BksIdempotencyEntry.Succeeded(first.TransactionSeqLogId + 1000, await RawDataAsync(database, "k-ce4")));

        var replay = await NoteAsync(engine, "olá", "k-ce4");

        Assert.Equal(first.TransactionSeqLogId + 1000, replay.TransactionSeqLogId);
    }

    [Fact]
    public async Task CacheWithoutAConcludedKey_GoesToTheDatabase_AndReplays()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = Engine(database);
        var first = await NoteAsync(engine, "olá", "k-ce5");
        var keyCalls = _kit.Calls.KeyCalls;

        var replay = await NoteAsync(engine, "olá", "k-ce5");

        Assert.Equal(first.Value, replay.Value);
        Assert.True(_kit.Calls.KeyCalls > keyCalls);
        Assert.Equal(2, _cache.Finds);
    }

    public void Dispose() => _spans.Dispose();

    private ServiceProvider Engine(NpgsqlConnection database, bool critical = false) =>
        _kit.Engine(database, configure: services => services
            .AddBksIdempotencyCache<TestIdempotencyCache>(critical)
            .AddSingleton(_cache));

    private static Task<string> RawDataAsync(NpgsqlConnection database, string key) =>
        SqlTestKit.ScalarAsync<string>(database, $"SELECT raw_data::text FROM bks.idempotency WHERE idempotency_key = '{key}'");

    /// <summary>Os spans da chave, guardados por um listener que tolera as suítes em paralelo.</summary>
    private sealed class KeySpans : IDisposable
    {
        private readonly ConcurrentQueue<Activity> _stopped = new();
        private readonly ActivityListener _listener;

        public KeySpans()
        {
            _listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == BksDiagnostics.SourceName,
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = _stopped.Enqueue,
            };
            ActivitySource.AddActivityListener(_listener);
        }

        public Activity Last(string key) => LastOrDefault(key) ?? throw new InvalidOperationException($"sem span da chave {key}");

        public Activity? LastOrDefault(string key) => _stopped.LastOrDefault(span =>
            span.OperationName == BksDiagnostics.IdempotencyCheckSpanName && Equals(span.GetTagItem(BksDiagnostics.IdempotencyKeyTag), key));

        public IEnumerable<string> Texts() => _stopped.SelectMany(span =>
            new[] { span.DisplayName, span.StatusDescription ?? string.Empty }
                .Concat(span.TagObjects.Select(tag => $"{tag.Key}={tag.Value}"))
                .Concat(span.Events.SelectMany(item => item.Tags.Select(tag => $"{item.Name}:{tag.Key}={tag.Value}"))));

        public void Dispose() => _listener.Dispose();
    }
}
