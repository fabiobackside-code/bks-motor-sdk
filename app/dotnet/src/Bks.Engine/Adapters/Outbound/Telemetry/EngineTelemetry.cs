using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace Bks.Engine.Adapters.Outbound.Telemetry;

/// <summary>Um span e uma medida de duração por chamada. Nenhum valor de campo entra aqui.</summary>
internal sealed class EngineTelemetry : IDisposable
{
    private static readonly ActivitySource Source = new(BksDiagnostics.SourceName);
    private static readonly Meter Meter = new(BksDiagnostics.SourceName);
    private static readonly Histogram<double> Duration = Meter.CreateHistogram<double>("bks.transaction.duration", "s");
    private static readonly Counter<long> PostProcessingFailures = Meter.CreateCounter<long>("bks.postprocessing.failures");

    private readonly Activity? activity;
    private readonly long startedAt = Stopwatch.GetTimestamp();
    private readonly string operation;
    private string outcome = "Failure";

    private EngineTelemetry(string operation, int? code, string channel)
    {
        this.operation = operation;
        activity = Source.StartActivity($"bks.transaction.{operation}");
        activity?.SetTag("bks.transaction.code", code).SetTag("bks.channel", channel);
    }

    /// <summary>Sem o código quando a chamada só tem o localizador da transação.</summary>
    public static EngineTelemetry Start(string operation, int? code, string channel) => new(operation, code, channel);

    /// <summary>O código e a tag da linha do catálogo, só no span do motor.</summary>
    public static void Identify(int code, string tag)
    {
        if (Activity.Current is { } span && span.Source == Source)
        {
            span.SetTag("bks.transaction.code", code).SetTag("bks.transaction.tag", tag);
        }
    }

    public static void TransactionEnded() => Activity.Current?.AddEvent(new ActivityEvent("bks.transaction.ended"));

    /// <summary>Só o tipo da exceção; a mensagem pode ter dado do usuário.</summary>
    public static void PostProcessingFailed(Exception exception)
    {
        PostProcessingFailures.Add(1);
        Activity.Current?.AddEvent(new ActivityEvent("bks.postprocessing.failed", tags: new ActivityTagsCollection([new("bks.exception.type", exception.GetType().Name)])));
    }

    public void Finish(BksResult<BksReply> result)
    {
        if (result.IsSuccess)
        {
            outcome = "Success";
            activity?.SetTag("bks.authorization.code", result.Value!.AuthorizationCode).SetTag("bks.idempotency.replay", result.Value.IsReplay)
                .SetTag("bks.transaction.status", result.Value.Status.ToString());
            return;
        }

        foreach (var error in result.Errors)
        {
            activity?.AddEvent(new ActivityEvent("bks.error", tags: new ActivityTagsCollection(
                [new("bks.error.code", error.Code), new("bks.error.tag", error.Tag), new("bks.error.kind", error.Kind.ToString()),
                    new("bks.error.field", error.Code == BksErrorCodes.InputUnknownField ? null : error.Field)])));
        }

        activity?.SetStatus(result.Errors[0].Kind == BksErrorKind.Infrastructure || result.Errors[0].StackTrace is not null
            ? ActivityStatusCode.Error
            : ActivityStatusCode.Unset);
    }

    public void Dispose()
    {
        activity?.SetTag("bks.outcome", outcome).Dispose();
        Duration.Record(
            Stopwatch.GetElapsedTime(startedAt).TotalSeconds,
            new KeyValuePair<string, object?>("bks.operation", operation),
            new KeyValuePair<string, object?>("bks.outcome", outcome));
    }
}
