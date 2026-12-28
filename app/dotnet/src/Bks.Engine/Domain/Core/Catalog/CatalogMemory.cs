using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Ports.Outbound;

namespace Bks.Engine.Domain.Core.Catalog;

/// <summary>O catálogo em memória, por banco. A gravação confere a versão no registro; a consulta relê a cada minuto.</summary>
internal sealed class CatalogMemory(TimeProvider clock)
{
    private static readonly TimeSpan QueryLifetime = TimeSpan.FromMinutes(1);
    private readonly ConcurrentDictionary<(string Database, string Code), Remembered> entries = new();
    private readonly ConcurrentDictionary<(string Database, string Code, int Version), CatalogEntry> versions = new();

    /// <summary>A versão que preparou uma transação. Versão publicada não muda, então fica para sempre.</summary>
    public async Task<CatalogEntry?> FindVersionAsync(IEngineDatabase database, string code, int version, CancellationToken ct)
    {
        var key = (database.Name, code, version);
        if (versions.TryGetValue(key, out var known))
        {
            return known;
        }

        var entry = await database.ReadCatalogVersionAsync(code, version, ct).ConfigureAwait(false);
        return entry is null ? null : versions.GetOrAdd(key, entry);
    }

    public async Task<CatalogEntry?> FindAsync(IEngineDatabase database, string code, bool reload, CancellationToken ct)
    {
        var key = (database.Name, code);
        if (!reload && entries.TryGetValue(key, out var known) && IsFresh(known))
        {
            return known.Entry;
        }

        var entry = await database.ReadCatalogAsync(code, ct).ConfigureAwait(false);
        if (entry is null)
        {
            entries.TryRemove(key, out _);
            return null;
        }

        entries[key] = new(entry, clock.GetUtcNow());
        return entry;
    }

    private bool IsFresh(Remembered known) =>
        known.Entry.Mode != TransactionMode.Query || clock.GetUtcNow() - known.ReadAt < QueryLifetime;

    private sealed record Remembered(CatalogEntry Entry, DateTimeOffset ReadAt);
}
