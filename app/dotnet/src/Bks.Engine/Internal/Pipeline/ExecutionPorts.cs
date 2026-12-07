using System;
using Bks.Engine.Extensibility;
using Bks.Engine.Internal.Ports;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>As portas que a sessão resolve do seu escopo e entrega ao núcleo, com o executor de cada código.</summary>
internal sealed record ExecutionPorts(
    IBksAuthorizer Authorizer,
    ICatalogReader Catalog,
    IdempotencyStep Keys,
    ISptRunner Runner,
    Func<Type, object> ExecutorOf,
    ITransactionLogReader Log);
