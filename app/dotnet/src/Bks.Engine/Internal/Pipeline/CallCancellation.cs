using System;
using System.Threading;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>Separa o cancelamento pedido pelo token da chamada de toda outra exceção.</summary>
internal static class CallCancellation
{
    /// <summary>Verdadeiro quando a exceção é falha a tratar: tudo, menos o cancelamento do próprio token da chamada.</summary>
    public static bool IsFailure(Exception exception, CancellationToken ct) =>
        exception is not OperationCanceledException || !ct.IsCancellationRequested;
}
