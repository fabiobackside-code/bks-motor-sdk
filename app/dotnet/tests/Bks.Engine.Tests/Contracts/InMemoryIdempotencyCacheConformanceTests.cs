using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Tests.Contracts;

public sealed class InMemoryIdempotencyCacheConformanceTests : IdempotencyCacheConformance
{
    protected override IBksIdempotencyCache CreateCache() => new InMemoryCache();

    protected override Task WarmAsync(IBksIdempotencyCache cache, BksIdempotencyLookup lookup, BksIdempotencyEntry entry)
    {
        ((InMemoryCache)cache).Entries[lookup] = entry;
        return Task.CompletedTask;
    }

    protected override Task BreakDownAsync(IBksIdempotencyCache cache)
    {
        ((InMemoryCache)cache).Down = true;
        return Task.CompletedTask;
    }

    /// <summary>O cache em memória mais simples que cumpre o contrato.</summary>
    private sealed class InMemoryCache : IBksIdempotencyCache
    {
        public ConcurrentDictionary<BksIdempotencyLookup, BksIdempotencyEntry> Entries { get; } = new();

        public bool Down { get; set; }

        public Task<BksResult<BksIdempotencyEntry?>> FindAsync(BksIdempotencyLookup lookup, CancellationToken ct) =>
            Task.FromResult(Down
                ? BksResult<BksIdempotencyEntry?>.Failure(new BksError(BksErrorType.Infrastructure, BksErrorOrigin.Network, 62951, "cache fora do ar"))
                : BksResult<BksIdempotencyEntry?>.Success(Entries.TryGetValue(lookup, out var entry) ? entry : null));
    }
}
