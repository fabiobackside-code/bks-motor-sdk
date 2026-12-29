using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Adapters.Outbound.Telemetry;
using Bks.Engine.Domain.Core.Contracts;
using Bks.Engine.Domain.Core.Pipeline;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;

namespace Bks.Engine.Domain.Services;

/// <summary>A etapa [40] na transação aberta: o código da aplicação, que pode chamar a procedure, ou só a procedure.</summary>
internal static class ProcessingService
{
    public static async Task<BksResult<BksPayload>> RunAsync(
        IEngineTransaction transaction, ReadyEntry ready, StepSet steps, BksStepContext context, CancellationToken ct)
    {
        var call = ready.Call(context);
        var output = steps.Processing is null
            ? await CallAsync(transaction, call!, ct).ConfigureAwait(false)
            : await RunStepAsync(transaction, steps.Processing, call, context, ct).ConfigureAwait(false);

        return output.IsSuccess && !output.Value!.IsObject
            ? BksResult<BksPayload>.Failure(ProcedureRefusal.OutputInvalid(steps.Processing?.GetType().Name ?? call!.ProcedureName))
            : output;
    }

    /// <summary>A etapa que encerrou a transação não tem resultado que valha, seja sucesso ou recusa.</summary>
    private static async Task<BksResult<BksPayload>> RunStepAsync(
        IEngineTransaction transaction, BksProcessingStep step, ProcedureCall? call, BksStepContext context, CancellationToken ct)
    {
        try
        {
            var output = await transaction.GuardAsync(() => step.RunAsync(
                new(context, transaction.Connection, call is null ? null : token => CallAsync(transaction, call, token)), ct)).ConfigureAwait(false);
            if (await transaction.IsOpenAsync(ct).ConfigureAwait(false))
            {
                return StepSource.Mark(output, step);
            }
        }
        catch (EngineDatabaseException failure) when (failure.Error.Code == BksErrorCodes.TransactionEnded)
        {
            // A chamada à procedure depois do encerramento sai como exceção de dentro da etapa.
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            if (await transaction.IsOpenAsync(ct).ConfigureAwait(false))
            {
                throw;
            }
        }

        EngineTelemetry.TransactionEnded();
        return BksResult<BksPayload>.Failure(BksError.Engine(
            BksErrorCodes.TransactionEnded, "A etapa encerrou a transação; o que ela gravou depois disso pode ter ficado fora do log.",
            source: step.GetType().Name));
    }

    private static async Task<BksResult<BksPayload>> CallAsync(IEngineTransaction transaction, ProcedureCall call, CancellationToken ct)
    {
        var reply = await transaction.CallAsync(call, ct).ConfigureAwait(false);
        if (reply.Refusal is not null)
        {
            return BksResult<BksPayload>.Failure(ProcedureRefusal.Checked(reply.Refusal, call.ProcedureName));
        }

        return reply.Output!.IsObject
            ? BksResult<BksPayload>.Success(reply.Output)
            : BksResult<BksPayload>.Failure(ProcedureRefusal.OutputInvalid(call.ProcedureName));
    }
}
