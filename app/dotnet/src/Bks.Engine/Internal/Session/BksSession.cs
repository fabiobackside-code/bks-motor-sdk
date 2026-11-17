using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Sessions;

namespace Bks.Engine.Internal.Session;

/// <summary>Sessão aberta: a identidade, a data e o escopo da unidade de trabalho.</summary>
internal sealed class BksSession(SessionOpening opening) : IBksSession
{
    private int _disposed;

    public BksIdentity Identity { get; } = opening.Identity!;

    public Guid CorrelationId { get; } = Guid.CreateVersion7();

    public DateOnly? ReferenceDate { get; } = opening.ReferenceDate;

    internal BksSecret ConnectionString { get; } = opening.ConnectionString!;

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0)
        {
            await opening.Scope.DisposeAsync();
        }
    }
}
