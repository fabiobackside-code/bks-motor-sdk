using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Globalization;
using System.Linq;
using Bks.Engine.Diagnostics;
using Bks.Engine.Sessions.Results;
using Xunit;

namespace Bks.Engine.Tests.Internal.Pipeline;

/// <summary>Uma medição do medidor do motor, com o trace em que foi feita.</summary>
internal sealed record EngineMeasurement(string Instrument, double Value, IReadOnlyDictionary<string, object?> Tags, ActivityTraceId Trace);

/// <summary>As medições do medidor do motor feitas sob a raiz deste teste, tolerando as suítes em paralelo.</summary>
internal sealed class MetricCapture : IDisposable
{
    private const string SourceName = "Bks.Engine.Tests.Metrics";

    private static readonly ActivitySource Source = new(SourceName);

    private static readonly string[] Identity =
        [BksDiagnostics.TransactionIdTag, BksDiagnostics.IdempotencyKeyTag, "enduser.id", "bks.user.id", "bks.device.id"];

    private readonly ConcurrentQueue<EngineMeasurement> _all = new();
    private readonly ActivityListener _activities;
    private readonly MeterListener _listener = new();
    private readonly Activity _root;

    public MetricCapture()
    {
        _activities = new ActivityListener
        {
            ShouldListenTo = source => source.Name == SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
        };
        ActivitySource.AddActivityListener(_activities);
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == BksDiagnostics.MeterName)
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        _listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) => Add(instrument, value, tags));
        _listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) => Add(instrument, value, tags));
        _listener.Start();
        _root = Source.StartActivity("metrics-test")!;
    }

    /// <summary>As medições deste teste.</summary>
    public IReadOnlyList<EngineMeasurement> Own => [.. _all.Where(item => item.Trace == _root.TraceId)];

    /// <summary>As medições deste teste no instrumento.</summary>
    public IReadOnlyList<EngineMeasurement> Of(string instrument) => [.. Own.Where(item => item.Instrument == instrument)];

    /// <summary>Nenhuma medição leva identidade, e todo <c>error.type</c> é nome de <see cref="BksErrorType"/>.</summary>
    public void AssertClosedAttributes()
    {
        foreach (var measurement in Own)
        {
            Assert.DoesNotContain(measurement.Tags.Keys, name => Identity.Contains(name));
            if (measurement.Tags.TryGetValue(BksDiagnostics.ErrorTypeTag, out var type))
            {
                Assert.Contains(Assert.IsType<string>(type), Enum.GetNames<BksErrorType>());
            }
        }
    }

    public void Dispose()
    {
        _root.Stop();
        _listener.Dispose();
        _activities.Dispose();
    }

    private void Add<T>(Instrument instrument, T value, ReadOnlySpan<KeyValuePair<string, object?>> tags)
        where T : struct, IConvertible
    {
        if (Activity.Current is { } current)
        {
            var named = tags.ToArray().ToDictionary(pair => pair.Key, pair => pair.Value);
            _all.Enqueue(new EngineMeasurement(instrument.Name, value.ToDouble(CultureInfo.InvariantCulture), named, current.TraceId));
        }
    }
}
