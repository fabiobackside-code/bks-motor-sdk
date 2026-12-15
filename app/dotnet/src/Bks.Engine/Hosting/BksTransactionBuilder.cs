using System;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Hosting;

/// <summary>Registro tipado de uma transação: a fábrica do envelope e o executor do código.</summary>
/// <typeparam name="TIn">A entrada que o consumidor passa a <c>ExecuteAsync</c>.</typeparam>
/// <typeparam name="TEnvelope">O envelope da transação.</typeparam>
/// <typeparam name="TOut">A saída da transação.</typeparam>
public sealed class BksTransactionBuilder<TIn, TEnvelope, TOut>
    where TEnvelope : BksTransactionEnvelope<TOut>
{
    internal BksTransactionBuilder()
    {
    }

    internal Func<BksEnvelopeSeed, TIn, TEnvelope>? Create { get; private set; }

    internal Func<BksEnvelopeSeed, BksRecordedExecution, TEnvelope?>? Rehydrate { get; private set; }

    internal string? ReversesCode { get; private set; }

    internal Type? ExecutorType { get; private set; }

    internal Type? ValidationType { get; private set; }

    internal Type? PostProcessingType { get; private set; }

    internal bool PostProcessingCritical { get; private set; }

    internal string? DuplicateStep { get; private set; }

    /// <summary>Declara a fábrica do envelope, pura: monta o envelope a partir da semente e da entrada.</summary>
    public BksTransactionBuilder<TIn, TEnvelope, TOut> Envelope(Func<BksEnvelopeSeed, TIn, TEnvelope> create)
    {
        ArgumentNullException.ThrowIfNull(create);
        Create = create;
        return this;
    }

    /// <summary>Declara a fábrica e a reidratação, puras; a reidratação monta o envelope da decisão a partir do gravado.</summary>
    public BksTransactionBuilder<TIn, TEnvelope, TOut> Envelope(
        Func<BksEnvelopeSeed, TIn, TEnvelope> create,
        Func<BksEnvelopeSeed, BksRecordedExecution, TEnvelope?> rehydrate)
    {
        ArgumentNullException.ThrowIfNull(rehydrate);
        Envelope(create);
        Rehydrate = rehydrate;
        return this;
    }

    /// <summary>Declara que o código é de estorno e desfaz o código informado.</summary>
    public BksTransactionBuilder<TIn, TEnvelope, TOut> Reverses(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ReversesCode = code;
        return this;
    }

    /// <summary>Declara o executor do código, resolvido do escopo da sessão.</summary>
    public BksTransactionBuilder<TIn, TEnvelope, TOut> Executor<TExecutor>()
        where TExecutor : BksExecutor<TEnvelope, TOut>
    {
        ExecutorType = typeof(TExecutor);
        return this;
    }

    /// <summary>Declara a validação pura da entrada, resolvida do escopo da sessão; uma por código.</summary>
    public BksTransactionBuilder<TIn, TEnvelope, TOut> Validation<TStep>()
        where TStep : BksValidationStep<TIn>
    {
        DuplicateStep ??= ValidationType is null ? null : "a validação";
        ValidationType = typeof(TStep);
        return this;
    }

    /// <summary>Declara o pós-processamento e a criticidade, sem padrão: o crítico segura a resposta; um por código.</summary>
    public BksTransactionBuilder<TIn, TEnvelope, TOut> PostProcessing<TStep>(bool critical)
        where TStep : BksPostProcessingStep<TEnvelope, TOut>
    {
        DuplicateStep ??= PostProcessingType is null ? null : "o pós-processamento";
        PostProcessingType = typeof(TStep);
        PostProcessingCritical = critical;
        return this;
    }
}
