using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Domain.Core.Pipeline;

/// <summary>As etapas registradas para um código.</summary>
internal sealed record StepPlan(string Code, IReadOnlyList<Type> Steps);

/// <summary>As etapas de uma execução, já criadas no escopo da sessão.</summary>
internal sealed record StepSet(
    BksPreProcessingStep? PreProcessing, BksValidationStep? Validation, BksProcessingStep? Processing, BksPostProcessingStep? PostProcessing)
{
    public static readonly StepSet None = new(null, null, null, null);

    public bool HasCode => this != None;
}

internal sealed class StepPlans(IEnumerable<StepPlan> plans)
{
    private readonly Dictionary<string, StepPlan> byCode = plans.ToDictionary(static plan => plan.Code, StringComparer.Ordinal);

    public StepSet Resolve(string code, IServiceProvider services)
    {
        if (!byCode.TryGetValue(code, out var plan))
        {
            return StepSet.None;
        }

        var steps = plan.Steps.Select(services.GetRequiredService).ToArray();
        return new(
            steps.OfType<BksPreProcessingStep>().SingleOrDefault(),
            steps.OfType<BksValidationStep>().SingleOrDefault(),
            steps.OfType<BksProcessingStep>().SingleOrDefault(),
            steps.OfType<BksPostProcessingStep>().SingleOrDefault());
    }
}
