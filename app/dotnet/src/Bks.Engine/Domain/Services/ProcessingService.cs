using System;
using System.Threading;
using System.Threading.Tasks;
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
            : StepSource.Mark(await transaction.GuardAsync(() => steps.Processing.RunAsync(
                new(context, transaction.Connection, call is null ? null : token => CallAsync(transaction, call, token)), ct)).ConfigureAwait(false), steps.Processing);

        if (output.IsSuccess && !output.Value!.IsObject)
        {
            throw new InvalidOperationException($"A saída de {context.TransactionCode} precisa ser um objeto JSON.");
        }

        return output;
    }

    private static async Task<BksResult<BksPayload>> CallAsync(IEngineTransaction transaction, ProcedureCall call, CancellationToken ct)
    {
        var reply = await transaction.CallAsync(call, ct).ConfigureAwait(false);
        return reply.Refusal is null ? BksResult<BksPayload>.Success(reply.Output!) : BksResult<BksPayload>.Failure(ProcedureRefusal.Checked(reply.Refusal, call.ProcedureName));
    }
}
