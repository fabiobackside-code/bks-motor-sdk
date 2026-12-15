using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using Bks.Engine.Diagnostics;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Session;

/// <summary>Spans e métrica da abertura da sessão; sem ouvinte, nenhum span é criado.</summary>
internal static class SessionTelemetry
{
    private const string Success = "Success";
    private const string Failure = "Failure";

    private static readonly ActivitySource Source = new(BksDiagnostics.SourceName);
    private static readonly Meter Meter = new(BksDiagnostics.MeterName);
    private static readonly Histogram<double> OpenDuration =
        Meter.CreateHistogram<double>(BksDiagnostics.SessionOpenDurationName, unit: "s", description: "Duração da abertura da sessão.");

    public static Activity? StartOpen(string? channel) =>
        Source.StartActivity(BksDiagnostics.SessionOpenSpanName)?.SetTag(BksDiagnostics.ChannelTag, channel ?? string.Empty);

    public static Activity? StartSecret() => Source.StartActivity(BksDiagnostics.SessionSecretSpanName);

    public static void TagRefusal(string reason) => Activity.Current?.SetTag(BksDiagnostics.IdentityRefusalTag, reason);

    public static void TagException(Exception exception) =>
        Activity.Current?.SetTag(BksDiagnostics.ExceptionTypeTag, exception.GetType().FullName);

    public static void RecordOpen(Activity? activity, string? channel, BksResult<IBksSession> result, TimeSpan elapsed)
    {
        var tags = new TagList
        {
            { BksDiagnostics.ChannelTag, channel ?? string.Empty },
            { BksDiagnostics.OutcomeTag, result.IsSuccess ? Success : Failure },
        };
        if (!result.IsSuccess)
        {
            tags.Add(BksDiagnostics.ErrorTypeTag, result.Error!.Type.ToString());
            MarkFailed(activity, result.Errors);
        }

        OpenDuration.Record(elapsed.TotalSeconds, tags);
    }

    private static void MarkFailed(Activity? activity, IReadOnlyList<BksError> errors)
    {
        if (activity is null)
        {
            return;
        }

        activity.SetStatus(ActivityStatusCode.Error);
        foreach (var error in errors)
        {
            activity.AddEvent(new ActivityEvent(BksDiagnostics.ErrorEventName, tags: new ActivityTagsCollection
            {
                [BksDiagnostics.ErrorTypeTag] = error.Type.ToString(),
                [BksDiagnostics.ErrorCodeTag] = error.Code,
                [BksDiagnostics.ErrorSourceTag] = error.Source,
            }));
        }
    }
}
