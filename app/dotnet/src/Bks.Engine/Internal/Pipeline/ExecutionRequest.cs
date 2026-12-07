using System;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>O que a sessão entrega ao núcleo: quem pede, o código, a entrada, a chave e o modo.</summary>
internal sealed record ExecutionRequest<TIn>(
    BksIdentity Identity,
    BksRequestHeader Header,
    Guid CorrelationId,
    DateOnly? ReferenceDate,
    string Code,
    TIn Input,
    string? IdempotencyKey,
    BksExecutionMode Mode,
    long? TransactionSeqLogId = null,
    BksTransactionKey? Original = null);
