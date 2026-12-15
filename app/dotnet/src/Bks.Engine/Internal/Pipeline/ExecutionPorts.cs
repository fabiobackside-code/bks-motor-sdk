using System;
using Bks.Engine.Extensibility;
using Bks.Engine.Internal.Ports;
using System.Threading.Tasks;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>As portas que a sessão resolve do seu escopo e entrega ao núcleo, com o executor de cada código.</summary>
internal sealed record ExecutionPorts(
    IBksAuthorizer Authorizer,
    ICatalogReader Catalog,
    IdempotencyStep Keys,
    ISptRunner Runner,
    Func<Type, object> ExecutorOf,
    ITransactionLogReader Log,
    Func<DetachedScope> OpenScope);

/// <summary>Um escopo próprio, fora da sessão, para o que roda depois da resposta; resolve tipos e se descarta.</summary>
internal sealed class DetachedScope(Func<Type, object> resolve, IAsyncDisposable scope) : IAsyncDisposable
{
    public object Resolve(Type type) => resolve(type);

    public ValueTask DisposeAsync() => scope.DisposeAsync();
}
