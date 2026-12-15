using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sessions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Sessions.SessionTestKit;

namespace Bks.Engine.Tests.Diagnostics;

[CollectionDefinition(nameof(TelemetryCollection), DisableParallelization = true)]
public sealed class TelemetryCollection;

[Collection(nameof(TelemetryCollection))]
public sealed class SessionTelemetryTests
{
    private const string Source = BksDiagnostics.SourceName;
    private const string OpenSpan = BksDiagnostics.SessionOpenSpanName;
    private const string SecretSpan = BksDiagnostics.SessionSecretSpanName;
    private const string Duration = BksDiagnostics.SessionOpenDurationName;

    [Fact]
    public void Names_AreTheOnesOfTheContract()
    {
        Assert.Equal("Bks.Engine", BksDiagnostics.SourceName);
        Assert.Equal("Bks.Engine", BksDiagnostics.MeterName);
        Assert.Equal("bks.session.open", BksDiagnostics.SessionOpenSpanName);
        Assert.Equal("bks.session.secret", BksDiagnostics.SessionSecretSpanName);
        Assert.Equal("bks.session.open.duration", BksDiagnostics.SessionOpenDurationName);
        Assert.Equal("bks.channel", BksDiagnostics.ChannelTag);
        Assert.Equal("bks.outcome", BksDiagnostics.OutcomeTag);
        Assert.Equal("error.type", BksDiagnostics.ErrorTypeTag);
        Assert.Equal("bks.error", BksDiagnostics.ErrorEventName);
        Assert.Equal("bks.error.code", BksDiagnostics.ErrorCodeTag);
        Assert.Equal("bks.error.source", BksDiagnostics.ErrorSourceTag);
    }

    [Fact]
    public async Task SuccessfulOpen_EmitsTheOpenSpan_WithTheSecretChild()
    {
        using var capture = new ActivityCapture();
        using var provider = Build(Options());

        await (await OpenAsync(provider)).Value!.DisposeAsync();

        var open = Assert.Single(capture.Stopped, activity => activity.OperationName == OpenSpan);
        Assert.Equal("wallet", open.GetTagItem(BksDiagnostics.ChannelTag));
        var secret = Assert.Single(capture.Stopped, activity => activity.OperationName == SecretSpan);
        Assert.Equal(open.SpanId, secret.ParentSpanId);
    }

    [Fact]
    public async Task FailedOpen_MarksTheSpanInError_AndRecordsTheErrors()
    {
        using var capture = new ActivityCapture();
        using var provider = Build(OptionsWithoutSecrets());

        await OpenAsync(provider);

        var open = Assert.Single(capture.Stopped, activity => activity.OperationName == OpenSpan);
        Assert.Equal(ActivityStatusCode.Error, open.Status);
        var errors = open.Events.Where(item => item.Name == BksDiagnostics.ErrorEventName).ToList();
        Assert.Equal(2, errors.Count);
        var technical = errors[0].Tags.ToDictionary(tag => tag.Key, tag => tag.Value);
        Assert.Equal(52001, technical[BksDiagnostics.ErrorCodeTag]);
        Assert.Equal("Infrastructure", technical[BksDiagnostics.ErrorTypeTag]);
        Assert.False(string.IsNullOrEmpty(technical[BksDiagnostics.ErrorSourceTag] as string));
    }

    [Fact]
    public async Task WithoutListener_NoActivityIsCreated()
    {
        var log = new CallLog();
        using var provider = Build(Options(), services => services
            .AddSingleton(log)
            .AddBksReferenceDateProvider<CurrentActivityDateProvider>());

        await (await OpenAsync(provider)).Value!.DisposeAsync();

        Assert.Equal(1, log.DateCalls);
        Assert.Null(CurrentActivityDateProvider.Seen);
    }

    [Fact]
    public async Task Duration_RecordsOneMeasurementPerOpen_WithAClosedSetOfAttributes()
    {
        using var capture = new MeasurementCapture(Duration);
        using var provider = Build(Options());
        var header = ValidHeader with { DeviceId = "dev-secret-1", UserId = "user-secret-1", ApproverId = "approver-secret-1" };

        await (await OpenAsync(provider, header)).Value!.DisposeAsync();
        await OpenAsync(provider, header with { UserId = null });

        Assert.Equal(2, capture.Measurements.Count);
        var success = capture.Measurements[0];
        Assert.Equal("wallet", success.Tags[BksDiagnostics.ChannelTag]);
        Assert.Equal("Success", success.Tags[BksDiagnostics.OutcomeTag]);
        Assert.False(success.Tags.ContainsKey(BksDiagnostics.ErrorTypeTag));
        var failure = capture.Measurements[1];
        Assert.Equal("Failure", failure.Tags[BksDiagnostics.OutcomeTag]);
        Assert.Equal("Security", failure.Tags[BksDiagnostics.ErrorTypeTag]);
        Assert.All(capture.Measurements, measurement => Assert.True(measurement.Value >= 0));
        Assert.DoesNotContain(capture.Measurements.SelectMany(item => item.Tags.Values), value => value is string text && text.Contains("secret-1", StringComparison.Ordinal));
    }

    [Fact]
    public async Task SecretNeverLeaks_ToSpansOrMetrics()
    {
        const string connection = "Host=db.example.com;Database=bks;Password=s3gr3d0;SSL Mode=Disable";
        using var spans = new ActivityCapture();
        using var metrics = new MeasurementCapture(Duration);
        using var provider = Build(Options(new() { ["ConnectionString"] = connection }));
        var header = ValidHeader with { Credential = "token-secret-1" };

        var result = await OpenAsync(provider, header);

        AssertFailure(result, BksErrorType.Infrastructure, 52002);
        var texts = spans.Texts().Concat(metrics.Texts()).ToList();
        Assert.NotEmpty(texts);
        Assert.DoesNotContain(texts, text => text.Contains("s3gr3d0", StringComparison.Ordinal));
        Assert.DoesNotContain(texts, text => text.Contains("token-secret-1", StringComparison.Ordinal));
    }

    [Fact]
    public async Task WithoutChannel_TagsAnEmptyChannel()
    {
        using var spans = new ActivityCapture();
        using var metrics = new MeasurementCapture(Duration);
        using var provider = Build(Options());

        await (await OpenAsync(provider, ValidHeader with { Channel = null })).Value!.DisposeAsync();

        var open = Assert.Single(spans.Stopped, activity => activity.OperationName == OpenSpan);
        Assert.Equal(string.Empty, open.GetTagItem(BksDiagnostics.ChannelTag));
        Assert.Equal(string.Empty, Assert.Single(metrics.Measurements).Tags[BksDiagnostics.ChannelTag]);
    }

    [Fact]
    public async Task Duration_MeasuresTheResolvedChannel_AndAnEmptyOneBeforeTheIdentity()
    {
        using var metrics = new MeasurementCapture(Duration);
        using var resolved = Build(Options(), services => services.AddScoped<IBksIdentityResolver, NormalizingResolver>());
        using var refused = Build(Options(), services => services.AddScoped<IBksIdentityResolver, RejectingIdentityResolver>());

        await (await OpenAsync(resolved, ValidHeader with { Channel = "canal-livre-1" })).Value!.DisposeAsync();
        await OpenAsync(refused, ValidHeader with { Channel = "canal-livre-2" });

        Assert.Equal(["app", string.Empty], metrics.Measurements.Select(item => item.Tags[BksDiagnostics.ChannelTag]));
    }

    private sealed class NormalizingResolver : IBksIdentityResolver
    {
        public Task<BksResult<BksIdentity>> ResolveAsync(BksRequestHeader header, CancellationToken ct) =>
            Task.FromResult(BksResult<BksIdentity>.Success(new BksIdentity { Subject = "u-1", TenantId = "acme", Channel = "app" }));
    }

    private sealed class ActivityCapture : IDisposable
    {
        private readonly ActivityListener _listener;

        public ActivityCapture()
        {
            _listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == Source,
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = Stopped.Add,
            };
            ActivitySource.AddActivityListener(_listener);
        }

        public List<Activity> Stopped { get; } = [];

        public IEnumerable<string> Texts() =>
            Stopped.SelectMany(activity => activity.TagObjects
                .Concat(activity.Events.SelectMany(item => item.Tags))
                .Select(tag => $"{tag.Key}={tag.Value}")
                .Append(activity.StatusDescription ?? string.Empty));

        public void Dispose() => _listener.Dispose();
    }

    private sealed class MeasurementCapture : IDisposable
    {
        private readonly MeterListener _listener = new();

        public MeasurementCapture(string instrument)
        {
            _listener.InstrumentPublished = (published, listener) =>
            {
                if (published.Meter.Name == Source && published.Name == instrument)
                {
                    listener.EnableMeasurementEvents(published);
                }
            };
            _listener.SetMeasurementEventCallback<double>((_, value, tags, _) =>
                Measurements.Add(new Measurement(value, tags.ToArray().ToDictionary(tag => tag.Key, tag => tag.Value))));
            _listener.Start();
        }

        public List<Measurement> Measurements { get; } = [];

        public IEnumerable<string> Texts() =>
            Measurements.SelectMany(item => item.Tags.Select(tag => $"{tag.Key}={tag.Value}"));

        public void Dispose() => _listener.Dispose();
    }

    private sealed record Measurement(double Value, Dictionary<string, object?> Tags);

    private sealed class CurrentActivityDateProvider(CallLog log) : IBksReferenceDateProvider
    {
        public static string? Seen { get; private set; }

        public Task<BksResult<DateOnly>> GetReferenceDateAsync(BksIdentity identity, CancellationToken ct)
        {
            log.DateCalls++;
            Seen = Activity.Current?.OperationName;
            return Task.FromResult(BksResult<DateOnly>.Success(FixedDateProvider.Date));
        }
    }
}
