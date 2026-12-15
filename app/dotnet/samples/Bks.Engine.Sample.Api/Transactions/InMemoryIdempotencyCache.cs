using System;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Sample.Api.Transactions;

/// <summary>Cache de idempotência em memória do exemplo: o motor só lê, e quem aquece é o endpoint.</summary>
public sealed class InMemoryIdempotencyCache : IBksIdempotencyCache
{
    /// <summary>A chave de configuração que liga o cache; desligado por padrão.</summary>
    public const string EnabledKey = "Sample:IdempotencyCache:Enabled";

    private readonly ConcurrentDictionary<BksIdempotencyLookup, BksIdempotencyEntry> _entries = new();

    /// <inheritdoc />
    public Task<BksResult<BksIdempotencyEntry?>> FindAsync(BksIdempotencyLookup lookup, CancellationToken ct) =>
        Task.FromResult(BksResult<BksIdempotencyEntry?>.Success(_entries.TryGetValue(lookup, out var entry) ? entry : null));

    /// <summary>Grava o sucesso da chamada com chave; a recusa não é gravada e segue respondida pelo banco.</summary>
    public void Warm<TOut>(BksIdempotencyLookup lookup, BksResult<TOut> result)
    {
        ArgumentNullException.ThrowIfNull(lookup);
        ArgumentNullException.ThrowIfNull(result);
        if (result.IsSuccess)
        {
            _entries[lookup] = BksIdempotencyEntry.Succeeded(result.TransactionSeqLogId, JsonSerializer.Serialize(result.Value, JsonSerializerOptions.Web));
        }
    }

    /// <summary>Aquece o cache registrado com o resultado da sessão; sem cache em memória, não faz nada.</summary>
    public static void WarmFrom<TOut>(IServiceProvider services, IBksSession session, string code, string? key, BksResult<TOut> result)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(session);
        if (key is not null && services.GetService<IBksIdempotencyCache>() is InMemoryIdempotencyCache cache)
        {
            cache.Warm(new BksIdempotencyLookup(session.Identity.TenantId, session.Identity.Channel ?? string.Empty, key, code), result);
        }
    }
}

/// <summary>Registro do cache em memória do exemplo, conforme a configuração.</summary>
public static class SampleIdempotencyCacheExtensions
{
    /// <summary>Registra o <see cref="InMemoryIdempotencyCache"/> só com <c>Sample:IdempotencyCache:Enabled</c> verdadeiro.</summary>
    public static IServiceCollection AddSampleIdempotencyCache(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return configuration.GetValue<bool>(InMemoryIdempotencyCache.EnabledKey)
            ? services.AddBksIdempotencyCache<InMemoryIdempotencyCache>()
            : services;
    }
}
