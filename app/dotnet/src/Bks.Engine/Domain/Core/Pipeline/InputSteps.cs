using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Catalog;

namespace Bks.Engine.Domain.Core.Pipeline;

/// <summary>A entrada pronta ou os erros. <c>LayoutRefused</c> diz que a recusa veio do layout, que pode estar velho na memória.</summary>
internal sealed record PreparedInput(BksStepContext Context, IReadOnlyList<BksError> Errors, bool LayoutRefused);

/// <summary>As etapas [10] e [20], sem banco.</summary>
internal static class InputSteps
{
    public static async Task<PreparedInput> RunAsync(CatalogEntry entry, BksTransactionContext transaction, StepSet steps, BksPayload received, CancellationToken ct)
    {
        var context = new BksStepContext(transaction, received);
        if (steps.PreProcessing is not null)
        {
            var early = entry.Input.Check(received).Where(static error => error.Code != BksErrorCodes.InputRequired).ToArray();
            if (early.Length > 0)
            {
                return new(context, early, LayoutRefused: true);
            }

            var completed = StepSource.Mark(await steps.PreProcessing.RunAsync(context, ct).ConfigureAwait(false), steps.PreProcessing);
            if (!completed.IsSuccess)
            {
                return new(context, completed.Errors, LayoutRefused: false);
            }

            context = context with { Payload = completed.Value! };
        }

        var errors = entry.Input.Check(context.Payload);
        if (errors.Count > 0)
        {
            return new(context, errors, LayoutRefused: true);
        }

        return new(context, steps.Validation is null ? [] : StepSource.Mark(await steps.Validation.RunAsync(context, ct).ConfigureAwait(false), steps.Validation), LayoutRefused: false);
    }
}
