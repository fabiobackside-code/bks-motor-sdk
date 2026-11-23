using System;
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

/// <summary>O registro de um código com os tipos da transação e a fábrica do envelope.</summary>
internal sealed record TransactionRegistration<TIn, TEnvelope, TOut>(
    string Code,
    Func<BksEnvelopeSeed, TIn, TEnvelope> Create,
    Type ExecutorType) : ITransactionRegistration
    where TEnvelope : BksTransactionEnvelope<TOut>
{
    public Type InputType => typeof(TIn);

    public Type OutputType => typeof(TOut);
}
