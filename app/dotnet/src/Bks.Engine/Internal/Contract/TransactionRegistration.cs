using System;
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
}

/// <summary>O registro visto pelos tipos de entrada e saída: cria o envelope e conduz o executor do código.</summary>
internal interface ITransactionBinding<in TIn, TOut>
{
    BksTransactionEnvelope<TOut> CreateEnvelope(BksEnvelopeSeed seed, TIn input);

    Task<BksResult<TOut>> RunAsync(
        object executor, BksTransactionEnvelope<TOut> envelope, BksActionMessage input, ActionGateway gateway, CancellationToken ct);
}

/// <summary>O registro de um código com os tipos da transação e a fábrica do envelope.</summary>
internal sealed record TransactionRegistration<TIn, TEnvelope, TOut>(
    string Code,
    Func<BksEnvelopeSeed, TIn, TEnvelope> Create,
    Type ExecutorType) : ITransactionRegistration, ITransactionBinding<TIn, TOut>
    where TEnvelope : BksTransactionEnvelope<TOut>
{
    public Type InputType => typeof(TIn);

    public Type OutputType => typeof(TOut);

    public BksTransactionEnvelope<TOut> CreateEnvelope(BksEnvelopeSeed seed, TIn input) => Create(seed, input);

    public Task<BksResult<TOut>> RunAsync(
        object executor, BksTransactionEnvelope<TOut> envelope, BksActionMessage input, ActionGateway gateway, CancellationToken ct) =>
        ((BksExecutor<TEnvelope, TOut>)executor).RunAsync((TEnvelope)envelope, input, gateway, ct);
}
