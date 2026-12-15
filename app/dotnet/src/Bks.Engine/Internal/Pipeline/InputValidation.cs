using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>A etapa <c>[10]</c>: roda a validação registrada do código, no span <c>step.10</c>, antes da chave e da <c>spt</c>.</summary>
internal static class InputValidation
{
    /// <summary>Os erros da validação; vazio quando o código não a registra ou ela aceita. A exceção sobe ao núcleo, que a traduz em <c>50002</c>.</summary>
    public static async Task<IReadOnlyList<BksError>> RunAsync<TIn>(
        ExecutionPorts ports, Type? validationType, ExecutionRequest<TIn> request, CancellationToken ct)
    {
        if (validationType is null)
        {
            return [];
        }

        using var step = PipelineStep.Open(BksDiagnostics.Step10SpanName, request.Code);
        var validation = (BksValidationStep<TIn>)ports.ExecutorOf(validationType);
        return step.Close(await validation.RunAsync(request.Input, ct).ConfigureAwait(false)).Errors;
    }
}
