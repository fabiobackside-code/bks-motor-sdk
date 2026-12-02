using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Sessions.Results;
using Xunit;

namespace Bks.Engine.Tests.Contracts;

/// <summary>Conformidade de um cache de idempotência: copie, herde e implemente os três membros.</summary>
public abstract class IdempotencyCacheConformance
{
    private static readonly BksIdempotencyLookup Lookup = LookupOf("acme", "wallet", "k-conf", "SAMPLE.NOTE");

    /// <summary>Um cache novo, vazio.</summary>
    protected abstract IBksIdempotencyCache CreateCache();

    /// <summary>Grava a entrada no cache, como o mecanismo de aquecimento do consumidor faria.</summary>
    protected abstract Task WarmAsync(IBksIdempotencyCache cache, BksIdempotencyLookup lookup, BksIdempotencyEntry entry);

    /// <summary>Deixa o cache fora do ar.</summary>
    protected abstract Task BreakDownAsync(IBksIdempotencyCache cache);

    [Fact]
    public async Task AbsentKey_ReturnsSuccessWithNull()
    {
        var found = await CreateCache().FindAsync(Lookup, CancellationToken.None);

        Assert.True(found.IsSuccess);
        Assert.Null(found.Value);
    }

    [Fact]
    public async Task WarmedSuccess_ReturnsTheSameRawDataAndTransactionId()
    {
        var cache = CreateCache();
        await WarmAsync(cache, Lookup, BksIdempotencyEntry.Succeeded(42, """{"transaction_id":42}"""));

        var found = await cache.FindAsync(Lookup, CancellationToken.None);

        Assert.True(found.Value!.IsSuccess);
        Assert.Equal(42L, found.Value.TransactionId);
        Assert.Equal("""{"transaction_id":42}""", found.Value.RawData);
    }

    [Fact]
    public async Task WarmedError_ReturnsTheSameError()
    {
        var cache = CreateCache();
        var error = new BksError(BksErrorType.Business, BksErrorOrigin.SqlBusiness, 62901, "recusada");
        await WarmAsync(cache, Lookup, BksIdempotencyEntry.Failed(null, error));

        var found = await cache.FindAsync(Lookup, CancellationToken.None);

        Assert.False(found.Value!.IsSuccess);
        Assert.Equal(error, found.Value.Error);
    }

    [Theory]
    [InlineData("beta", "wallet", "k-conf", "SAMPLE.NOTE")]
    [InlineData("acme", "clinic", "k-conf", "SAMPLE.NOTE")]
    [InlineData("acme", "wallet", "k-other", "SAMPLE.NOTE")]
    [InlineData("acme", "wallet", "k-conf", "SAMPLE.NOTE.OTHER")]
    public async Task AnotherTenantChannelKeyOrCode_DoesNotFindTheEntry(string tenant, string channel, string key, string code)
    {
        var cache = CreateCache();
        await WarmAsync(cache, Lookup, BksIdempotencyEntry.Succeeded(42, "{}"));

        var found = await cache.FindAsync(LookupOf(tenant, channel, key, code), CancellationToken.None);

        Assert.True(found.IsSuccess);
        Assert.Null(found.Value);
    }

    [Fact]
    public async Task CacheDown_ReturnsFailure_WithoutThrowing()
    {
        var cache = CreateCache();
        await BreakDownAsync(cache);

        var found = await cache.FindAsync(Lookup, CancellationToken.None);

        Assert.False(found.IsSuccess);
        Assert.NotEmpty(found.Errors);
    }

    /// <summary>A consulta que o motor monta; o construtor não é público, porque só o motor a cria.</summary>
    protected static BksIdempotencyLookup LookupOf(string tenant, string channel, string key, string code) =>
        (BksIdempotencyLookup)typeof(BksIdempotencyLookup)
            .GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, [typeof(string), typeof(string), typeof(string), typeof(string)])!
            .Invoke([tenant, channel, key, code]);
}
