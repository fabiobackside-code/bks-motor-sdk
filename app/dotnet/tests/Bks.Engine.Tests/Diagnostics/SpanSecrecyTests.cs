using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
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
public sealed class SpanSecrecyTests
{
    private const string Payload = "SEGREDO-PAYLOAD";
    private const string Output = "SEGREDO-SAIDA";
    private const string Message = "SEGREDO-MENSAGEM";
    private const string Thrown = "SEGREDO-EXCECAO";
    private const string Key = "chave-crua-11";

    private static readonly string[] Markers = [Payload, Output, Message, Thrown];

    [Fact]
    public async Task SuccessRefusalAndException_LeaveNoMarkerInSpansNorMetrics_AndTheKeyGoesRaw()
    {
        using var spans = new SpanCapture();
        using var metrics = new MetricCapture();

        await RunAsync(new RecordingRunner { Respond = WithOutput }, Key);
        await RunAsync(new RecordingRunner { Respond = RefusingTheExecute }, $"{Key}-r");
        await RunAsync(new RecordingRunner { Respond = _ => throw new InvalidOperationException(Thrown) }, $"{Key}-x");

        var texts = Texts(spans.Stopped).Concat(metrics.Own.SelectMany(item => item.Tags.Values.Select(value => $"{value}"))).ToList();
        Assert.DoesNotContain(texts, text => Markers.Any(marker => text.Contains(marker, StringComparison.Ordinal)));
        Assert.Contains(spans.Stopped, span => span.OperationName == BksDiagnostics.IdempotencyCheckSpanName
            && Equals(span.GetTagItem(BksDiagnostics.IdempotencyKeyTag), Key));
    }

    private static async Task RunAsync(RecordingRunner runner, string key)
    {
        using var provider = ExecutorTestKit.Build(runner, NoteRow(), new RecordingKeyStore(new FlowLog()),
            configure: services => services.AddSingleton<ISptRunner>(runner));
        var opened = await SessionTestKit.OpenAsync(provider);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        await session.ExecuteAsync<NoteInput, NoteOutput>(Note, new NoteInput(Payload), key, TestContext.Current.CancellationToken);
    }

    private static SptOutcome WithOutput(SptCall call) => RecordingRunner.Ok(call) with { PayloadOut = $$"""{"note": "{{Output}}"}""" };

    private static SptOutcome RefusingTheExecute(SptCall call) =>
        RecordingRunner.Has(call, BksAction.Execute)
            ? new SptOutcome(62906, null, $$"""{"type":"Business","code":62906,"message":"{{Message}}"}""", 0)
            : RecordingRunner.Ok(call);

    private static IEnumerable<string> Texts(IEnumerable<Activity> activities) =>
        activities.SelectMany(activity => activity.TagObjects
            .Concat(activity.Events.SelectMany(item => item.Tags))
            .Select(tag => $"{tag.Value}")
            .Concat(activity.Events.Select(item => item.Name))
            .Append(activity.DisplayName)
            .Append(activity.StatusDescription ?? string.Empty));
}
