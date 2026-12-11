using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Pipeline;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Contract;

/// <summary>O registro de um código, sem os tipos genéricos, para a sessão achá-lo pelo código.</summary>
internal interface ITransactionRegistration
{
    string Code { get; }

    Type InputType { get; }

    Type OutputType { get; }

    Type ExecutorType { get; }

    string? ReversesCode { get; }

    TransactionSteps Steps { get; }

    /// <summary>Avalia pelo núcleo com a saída do registro; verdadeiro quando a transação passaria até a regra.</summary>
    Task<BksResult<bool>> EvaluateAsync<TIn>(CompleteExecution execution, ExecutionRequest<TIn> request, CancellationToken ct);
}

/// <summary>As etapas opcionais do código: a validação da entrada e o pós-processamento com a criticidade.</summary>
internal sealed record TransactionSteps(Type? ValidationType, Type? PostProcessingType, bool PostProcessingCritical)
{
    public static TransactionSteps None { get; } = new(null, null, false);
}

/// <summary>O registro visto só pela saída: conduz o pós-processamento do código com o envelope no tipo dele.</summary>
internal interface IPostProcessingBinding<TOut>
{
    Task<BksResult<bool>> PostProcessAsync(
        object step, BksTransactionEnvelope<TOut> envelope, BksResult<TOut> outcome, BksPendingDecision<TOut> decision, CancellationToken ct);

    Task<BksResult<TOut>> DecideAsync(
        object executor, BksTransactionEnvelope<TOut> envelope, TOut executed, BksAction decision, BksError cause, ActionGateway gateway, CancellationToken ct);

    Task<BksResult<TOut>> UndoAsync(
        object executor, BksTransactionEnvelope<TOut> envelope, IReadOnlyList<BksError> errors, ActionGateway gateway, CancellationToken ct);
}

/// <summary>O registro visto pelos tipos de entrada e saída: cria o envelope e conduz o executor do código.</summary>
internal interface ITransactionBinding<TIn, TOut> : IPostProcessingBinding<TOut>
{
    BksTransactionEnvelope<TOut> CreateEnvelope(BksEnvelopeSeed seed, TIn input);

    Task<BksResult<TOut>> RunAsync(
        object executor, BksTransactionEnvelope<TOut> envelope, BksActionMessage input, ActionGateway gateway, CancellationToken ct);
}

/// <summary>O registro visto só pela saída: reidrata o envelope da pendente e conduz a decisão.</summary>
internal interface IDecisionBinding<TOut> : IPostProcessingBinding<TOut>
{
    BksTransactionEnvelope<TOut>? Rehydrate(BksEnvelopeSeed seed, BksRecordedExecution recorded);
}

/// <summary>O registro de um código com os tipos da transação e as fábricas do envelope.</summary>
internal sealed record TransactionRegistration<TIn, TEnvelope, TOut>(
    string Code,
    Func<BksEnvelopeSeed, TIn, TEnvelope> Create,
    Type ExecutorType,
    Func<BksEnvelopeSeed, BksRecordedExecution, TEnvelope?>? RehydrateFrom = null,
    string? ReversesCode = null,
    TransactionSteps? StepsDeclared = null)
    : ITransactionRegistration, ITransactionBinding<TIn, TOut>, IDecisionBinding<TOut>
    where TEnvelope : BksTransactionEnvelope<TOut>
{
    public Type InputType => typeof(TIn);

    public Type OutputType => typeof(TOut);

    public TransactionSteps Steps => StepsDeclared ?? TransactionSteps.None;

    public BksTransactionEnvelope<TOut> CreateEnvelope(BksEnvelopeSeed seed, TIn input) => Create(seed, input);

    public async Task<BksResult<bool>> EvaluateAsync<TRequest>(CompleteExecution execution, ExecutionRequest<TRequest> request, CancellationToken ct)
    {
        var evaluated = await execution.ExecuteAsync<TRequest, TOut>(request, ct).ConfigureAwait(false);
        return evaluated.IsSuccess ? BksResult<bool>.Success(true) : BksResult<bool>.Failure(evaluated.Errors);
    }

    public Task<BksResult<TOut>> RunAsync(
        object executor, BksTransactionEnvelope<TOut> envelope, BksActionMessage input, ActionGateway gateway, CancellationToken ct) =>
        ((BksExecutor<TEnvelope, TOut>)executor).RunAsync((TEnvelope)envelope, input, gateway, ct);

    public Task<BksResult<bool>> PostProcessAsync(
        object step, BksTransactionEnvelope<TOut> envelope, BksResult<TOut> outcome, BksPendingDecision<TOut> decision, CancellationToken ct) =>
        ((BksPostProcessingStep<TEnvelope, TOut>)step).RunAsync((TEnvelope)envelope, outcome, decision, ct);

    public BksTransactionEnvelope<TOut>? Rehydrate(BksEnvelopeSeed seed, BksRecordedExecution recorded) =>
        RehydrateFrom is null ? Create(seed, recorded.ReadInput<TIn>()!) : RehydrateFrom(seed, recorded);

    public Task<BksResult<TOut>> DecideAsync(
        object executor, BksTransactionEnvelope<TOut> envelope, TOut executed, BksAction decision, BksError cause, ActionGateway gateway, CancellationToken ct) =>
        ((BksExecutor<TEnvelope, TOut>)executor).DecideAsync((TEnvelope)envelope, executed, decision, cause, gateway, ct);

    public Task<BksResult<TOut>> UndoAsync(
        object executor, BksTransactionEnvelope<TOut> envelope, IReadOnlyList<BksError> errors, ActionGateway gateway, CancellationToken ct) =>
        ((BksExecutor<TEnvelope, TOut>)executor).UndoAsync((TEnvelope)envelope, errors, gateway, ct);
}
