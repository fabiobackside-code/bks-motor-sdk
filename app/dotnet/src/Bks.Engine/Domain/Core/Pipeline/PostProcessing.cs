using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Adapters.Outbound.Telemetry;

namespace Bks.Engine.Domain.Core.Pipeline;

/// <summary>A etapa [50]. A transação já está gravada, então nenhuma falha daqui muda o resultado.</summary>
internal static class PostProcessing
{
    public static async Task<BksReply> RunAsync(StepSet steps, BksStepContext context, BksReply reply, CancellationToken ct)
    {
        if (steps.PostProcessing is null)
        {
            return reply;
        }

        try
        {
            await steps.PostProcessing.RunAsync(new(context, reply), ct).ConfigureAwait(false);
            return reply;
        }
        catch (Exception exception)
        {
            EngineTelemetry.PostProcessingFailed(exception);
            return reply with { PostProcessingFailed = true };
        }
    }
}
