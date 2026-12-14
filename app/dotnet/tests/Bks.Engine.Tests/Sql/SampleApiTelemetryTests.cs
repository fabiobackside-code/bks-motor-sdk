using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Sample.Api.Transactions;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Bks.Engine.Tests.Sql;

public sealed class SampleApiTelemetryTests
{
    private const string ChildSource = "Bks.Engine.Tests.SampleApiTelemetry";

    [Fact]
    public async Task Route_OpensAServerSpan_ThatParentsTheEngineSpans()
    {
        var code = $"T.{Guid.NewGuid():N}";
        var spans = new ConcurrentBag<Activity>();
        using var listener = Listen(spans);
        using var child = new ActivitySource(ChildSource);
        string? childParent = null;

        await SampleTelemetry.TraceAsync(Context("k-segredo"), _ =>
        {
            using var engine = child.StartActivity("bks.transaction.execute");
            childParent = engine?.ParentSpanId.ToHexString();
            return ValueTask.FromResult<object?>(Results.Ok());
        }, new TracedRoute("WALLET", code, "execute"));

        var route = Assert.Single(spans, span => span.Source.Name == SampleTelemetry.Name && Equals(span.GetTagItem("sample.transaction.code"), code));
        Assert.Equal(ActivityKind.Server, route.Kind);
        Assert.Equal("POST /wallet/payments", route.DisplayName);
        Assert.Equal(route.SpanId.ToHexString(), childParent);
        Assert.Equal("WALLET", route.GetTagItem("sample.channel"));
        Assert.Equal("execute", route.GetTagItem("sample.operation"));
        Assert.Equal(200, route.GetTagItem("http.response.status_code"));
        Assert.Equal(ActivityStatusCode.Unset, route.Status);
    }

    [Fact]
    public async Task Refusal_MarksTheSpanAsError_AndTheKeyEntersOnlyAsPresence()
    {
        var code = $"T.{Guid.NewGuid():N}";
        var spans = new ConcurrentBag<Activity>();
        using var listener = Listen(spans);

        await SampleTelemetry.TraceAsync(Context("k-segredo"), _ =>
            ValueTask.FromResult<object?>(Results.Json(new { }, statusCode: StatusCodes.Status422UnprocessableEntity)),
            new TracedRoute("WALLET", code, "execute"));

        var route = Assert.Single(spans, span => Equals(span.GetTagItem("sample.transaction.code"), code));
        Assert.Equal(ActivityStatusCode.Error, route.Status);
        Assert.Equal(422, route.GetTagItem("http.response.status_code"));
        Assert.Equal(true, route.GetTagItem("sample.idempotency_key.present"));
        Assert.DoesNotContain(route.TagObjects, tag => Equals(tag.Value, "k-segredo"));
    }

    [Fact]
    public async Task Call_IsCounted_ByChannelCodeOperationAndStatus()
    {
        var code = $"T.{Guid.NewGuid():N}";
        var measurements = new ConcurrentBag<(long Value, Dictionary<string, object?> Tags)>();
        using var meters = new MeterListener
        {
            InstrumentPublished = (instrument, listener) =>
            {
                if (instrument.Meter.Name == SampleTelemetry.Name && instrument.Name == SampleTelemetry.CallsInstrument)
                {
                    listener.EnableMeasurementEvents(instrument);
                }
            },
        };
        meters.SetMeasurementEventCallback<long>((_, value, tags, _) =>
            measurements.Add((value, tags.ToArray().ToDictionary(tag => tag.Key, tag => tag.Value))));
        meters.Start();

        await SampleTelemetry.TraceAsync(Context(null), _ =>
            ValueTask.FromResult<object?>(Results.Json(new { }, statusCode: StatusCodes.Status422UnprocessableEntity)),
            new TracedRoute("WALLET", code, "evaluate"));

        var call = Assert.Single(measurements, measurement => Equals(measurement.Tags["sample.transaction.code"], code));
        Assert.Equal(1L, call.Value);
        Assert.Equal("WALLET", call.Tags["sample.channel"]);
        Assert.Equal("evaluate", call.Tags["sample.operation"]);
        Assert.Equal(422, call.Tags["http.response.status_code"]);
    }

    private static ActivityListener Listen(ConcurrentBag<Activity> spans)
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name is SampleTelemetry.Name or ChildSource,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = spans.Add,
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }

    private static DefaultEndpointFilterInvocationContext Context(string? key)
    {
        var http = new DefaultHttpContext();
        http.Request.Method = "POST";
        http.Request.Path = "/wallet/payments";
        if (key is not null)
        {
            http.Request.Headers[TransactionEndpoints.KeyHeader] = key;
        }

        return new DefaultEndpointFilterInvocationContext(http);
    }
}
