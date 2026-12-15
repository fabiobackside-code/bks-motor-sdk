using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Tests.Internal.Pipeline;

/// <summary>Como o cache de teste responde.</summary>
public enum CacheMode
{
    Answering,
    Down,
    Throwing,
    Waiting,
}

/// <summary>O estado do cache de teste, compartilhado com o teste pelo contêiner.</summary>
internal sealed class CacheScript
{
    public const string SecretMessage = "segredo-do-cache-host=10.0.0.9;senha=xyz";
    public const int DownCode = 62950;

    private int _finds;

    public CacheMode Mode { get; set; } = CacheMode.Answering;

    public ConcurrentDictionary<BksIdempotencyLookup, BksIdempotencyEntry> Entries { get; } = new();

    public int Finds => Volatile.Read(ref _finds);

    public void CountFind() => Interlocked.Increment(ref _finds);

    public void Warm(string key, string code, BksIdempotencyEntry entry) =>
        Entries[new BksIdempotencyLookup("acme", "wallet", key, code)] = entry;
}

/// <summary>Cache de teste: responde do que foi aquecido, cai, lança ou espera o cancelamento.</summary>
internal sealed class TestIdempotencyCache(CacheScript script) : IBksIdempotencyCache
{
    public async Task<BksResult<BksIdempotencyEntry?>> FindAsync(BksIdempotencyLookup lookup, CancellationToken ct)
    {
        script.CountFind();
        switch (script.Mode)
        {
            case CacheMode.Down:
                return BksResult<BksIdempotencyEntry?>.Failure(
                    new BksError(BksErrorType.Infrastructure, BksErrorOrigin.Network, CacheScript.DownCode, CacheScript.SecretMessage));
            case CacheMode.Throwing:
                throw new InvalidOperationException(CacheScript.SecretMessage);
            case CacheMode.Waiting:
                await Task.Delay(Timeout.Infinite, ct);
                break;
        }

        return BksResult<BksIdempotencyEntry?>.Success(script.Entries.TryGetValue(lookup, out var entry) ? entry : null);
    }
}
