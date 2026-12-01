using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Internal.Pipeline;
using Bks.Engine.Tests.Sessions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Diagnostics;

[Collection(nameof(TelemetryCollection))]
public sealed class ExecutionTelemetryTests
{
    private const string ExecuteSpan = "bks.transaction.execute";
    private const string CatalogSpan = "bks.catalog.resolve";
    private const string Step20Span = "step.20";
    private const string KeySpan = "bks.idempotency.check";
    private const string Step40Span = "step.40";
    private const string SptSpan = "bks.spt.exec";
    private const string ProcedureTag = "bks.procedure";
    private const string ActionTag = "bks.transaction.action";
    private const string Sentinel = "sentinela-123";

    [Fact]
    public async Task NoteWithIdempotency_EmitsTheSpansOfTheKey_AndOneSptSpanPerCall()
    {
        using var spans = new SpanCapture();
        var runner = new RecordingRunner();
        using var provider = ExecutorTestKit.Build(runner, NoteRow(), new RecordingKeyStore(new FlowLog()));

        var result = await ExecuteAsync<NoteOutput>(provider, "k-50");

        Assert.True(result.IsSuccess);
        Assert.Equal(
            Sorted(ExecuteSpan, CatalogSpan, Step20Span, KeySpan, Step40Span, SptSpan, SptSpan, SptSpan),
            Sorted([.. OfTheExecution(spans).Select(activity => activity.OperationName)]));
        AssertSptSpans(spans);
    }

    [Fact]
    public async Task ReadWithoutIdempotency_HasNoSpanOfTheKey()
    {
        using var spans = new SpanCapture();
        var runner = new RecordingRunner();
        using var provider = ExecutorTestKit.Build(runner, ExecutorTestKit.ReadRow());

        var result = await ExecuteAsync<NoteOutput>(provider, null);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            Sorted(ExecuteSpan, CatalogSpan, Step40Span, SptSpan, SptSpan, SptSpan),
            Sorted([.. OfTheExecution(spans).Select(activity => activity.OperationName)]));
        AssertSptSpans(spans);
    }

    [Fact]
    public async Task Failure_RecordsOneErrorEventPerError_WithoutThePayload()
    {
        using var spans = new SpanCapture();
        var runner = new RecordingRunner { Respond = RefuseTheExecute };
        using var provider = ExecutorTestKit.Build(runner, NoteRow(usesIdempotency: false));

        var result = await RunWithTextAsync(provider, Sentinel);

        Assert.False(result.IsSuccess);
        var execute = spans.Single(ExecuteSpan);
        Assert.Equal(result.Errors.Count, execute.Events.Count(item => item.Name == BksDiagnostics.ErrorEventName));
        Assert.DoesNotContain(Texts(spans.Stopped), text => text.Contains(Sentinel, StringComparison.Ordinal));
    }

    [Fact]
    public async Task WithoutListener_NoActivityOfTheEngineIsCreated()
    {
        var runner = new ActivityProbe();
        using var provider = ExecutorTestKit.Build(new RecordingRunner(), NoteRow(usesIdempotency: false),
            configure: services => services.AddSingleton<ISptRunner>(runner));

        var result = await ExecuteAsync<NoteOutput>(provider, null);

        Assert.True(result.IsSuccess);
        Assert.Equal(3, runner.Seen.Count);
        Assert.All(runner.Seen, source => Assert.NotEqual(BksDiagnostics.SourceName, source));
    }

    private static IEnumerable<Activity> OfTheExecution(SpanCapture spans)
    {
        var execute = spans.Single(ExecuteSpan);
        return spans.Stopped.Where(activity => activity.TraceId == execute.TraceId);
    }

    private static void AssertSptSpans(SpanCapture spans)
    {
        var calls = spans.Stopped.Where(activity => activity.OperationName == SptSpan).ToList();
        Assert.All(calls, call =>
        {
            Assert.Equal("bks_sample.spt_sample_note", call.GetTagItem(ProcedureTag));
            Assert.NotNull(call.GetTagItem(ActionTag));
        });
        Assert.Equal(3, calls.Select(call => call.GetTagItem(ActionTag)).Distinct().Count());
    }

    private static SptOutcome RefuseTheExecute(SptCall call) =>
        RecordingRunner.Has(call, BksAction.Execute)
            ? new SptOutcome(62906, null, """{"type":"Business","code":62906,"message":"recusa do Execute"}""", 0)
            : RecordingRunner.Ok(call);

    private static async Task<BksResult<NoteOutput>> RunWithTextAsync(ServiceProvider provider, string text)
    {
        var opened = await SessionTestKit.OpenAsync(provider);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        return await session.ExecuteAsync<NoteInput, NoteOutput>(Note, new NoteInput(text), null, TestContext.Current.CancellationToken);
    }

    private static List<string> Sorted(params string[] names) => [.. names.Order(StringComparer.Ordinal)];

    private static IEnumerable<string> Texts(IEnumerable<Activity> activities) =>
        activities.SelectMany(activity => activity.TagObjects
            .Concat(activity.Events.SelectMany(item => item.Tags))
            .Select(tag => $"{tag.Key}={tag.Value}")
            .Concat(activity.Events.Select(item => item.Name))
            .Append(activity.StatusDescription ?? string.Empty));

    private sealed class ActivityProbe : ISptRunner
    {
        private readonly List<string?> _seen = [];

        public IReadOnlyList<string?> Seen
        {
            get
            {
                lock (_seen)
                {
                    return [.. _seen];
                }
            }
        }

        public Task<BksResult<SptOutcome>> RunAsync(SptCall call, CancellationToken ct)
        {
            lock (_seen)
            {
                _seen.Add(Activity.Current?.Source.Name);
            }

            return Task.FromResult(BksResult<SptOutcome>.Success(RecordingRunner.Ok(call)));
        }
    }
}
