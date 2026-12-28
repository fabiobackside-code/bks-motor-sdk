using System;
using System.Collections.Generic;
using System.Linq;
using Bks.Engine.Domain.Core.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Bks.Engine;

/// <summary>As etapas em código de uma transação. A ordem do registro não importa: quem ordena é o motor.</summary>
public sealed class BksTransactionBuilder
{
    private static readonly Type[] Stages =
        [typeof(BksPreProcessingStep), typeof(BksValidationStep), typeof(BksProcessingStep), typeof(BksPostProcessingStep)];

    private readonly string code;
    private readonly IServiceCollection services;
    private readonly Dictionary<Type, Type> steps = [];

    internal BksTransactionBuilder(string code, IServiceCollection services) => (this.code, this.services) = (code, services);

    /// <summary>Acrescenta uma etapa; no máximo uma de cada tipo.</summary>
    public BksTransactionBuilder Step<T>() where T : BksStep
    {
        var stage = Stages.FirstOrDefault(static stage => stage.IsAssignableFrom(typeof(T)))
            ?? throw new InvalidOperationException($"{typeof(T).Name} não é uma etapa do motor.");
        if (!steps.TryAdd(stage, typeof(T)))
        {
            throw new InvalidOperationException($"{code} já tem uma etapa {stage.Name}.");
        }

        services.TryAddScoped<T>();
        return this;
    }

    internal StepPlan Build() => steps.Count > 0
        ? new(code, [.. steps.Values])
        : throw new InvalidOperationException($"{code} foi registrada sem nenhuma etapa.");
}
