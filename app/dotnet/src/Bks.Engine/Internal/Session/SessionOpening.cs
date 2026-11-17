using System;
using Bks.Engine.Extensibility;
using Bks.Engine.Sessions;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Internal.Session;

/// <summary>Contexto da abertura: o estado que a cascata acumula, passo a passo.</summary>
internal sealed class SessionOpening(BksRequestHeader header, AsyncServiceScope scope)
{
    public BksRequestHeader Header { get; } = header;

    public AsyncServiceScope Scope { get; } = scope;

    public BksIdentity? Identity { get; set; }

    public BksSecret? ConnectionString { get; set; }

    public DateOnly? ReferenceDate { get; set; }

    public T? Find<T>()
        where T : class =>
        Scope.ServiceProvider.GetService<T>();

    public T Require<T>()
        where T : class =>
        Find<T>() ?? throw new InvalidOperationException($"{typeof(T).Name} não está registrado no contêiner.");
}
