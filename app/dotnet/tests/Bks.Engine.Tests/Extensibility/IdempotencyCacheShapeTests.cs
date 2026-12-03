using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Sessions.Results;
using Xunit;

namespace Bks.Engine.Tests.Extensibility;

public sealed class IdempotencyCacheShapeTests
{
    public const string CacheTypeName = "Bks.Engine.Extensibility.IBksIdempotencyCache";
    public const string LookupTypeName = "Bks.Engine.Extensibility.BksIdempotencyLookup";
    public const string EntryTypeName = "Bks.Engine.Extensibility.BksIdempotencyEntry";

    [Fact]
    public void Cache_HasOnlyFindAsync_ReturningAResultOfTheEntry()
    {
        var cache = EngineType(CacheTypeName);

        var member = Assert.Single(cache.GetMembers(BindingFlags.Public | BindingFlags.Instance));
        var find = Assert.IsAssignableFrom<MethodInfo>(member);
        Assert.Equal("FindAsync", find.Name);
        Assert.Equal(typeof(Task<>).MakeGenericType(typeof(BksResult<>).MakeGenericType(EngineType(EntryTypeName))), find.ReturnType);
        Assert.Equal([EngineType(LookupTypeName), typeof(CancellationToken)], find.GetParameters().Select(parameter => parameter.ParameterType));
    }

    [Fact]
    public void Lookup_IsASealedRecord_WithAPublicConstructor_CarryingTheKeyAndTheCode()
    {
        var lookup = EngineType(LookupTypeName);

        Assert.True(lookup.IsSealed && IsRecord(lookup), "BksIdempotencyLookup deve ser sealed record");
        var constructor = Assert.Single(lookup.GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        Assert.Equal([typeof(string), typeof(string), typeof(string), typeof(string)],
            constructor.GetParameters().Select(parameter => parameter.ParameterType));
        Assert.All(new[] { "TenantId", "Channel", "IdempotencyKey", "TransactionCode" }, name =>
            Assert.Equal(typeof(string), lookup.GetProperty(name)?.PropertyType));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Lookup_RefusesANullArgument(int position)
    {
        var arguments = new object?[] { "acme", "wallet", "k-1", "SAMPLE.NOTE" };
        arguments[position] = null;
        var constructor = Assert.Single(EngineType(LookupTypeName).GetConstructors(BindingFlags.Public | BindingFlags.Instance));

        var thrown = Assert.Throws<TargetInvocationException>(() => constructor.Invoke(arguments));

        Assert.IsType<ArgumentNullException>(thrown.InnerException);
    }

    [Fact]
    public void Entry_IsASealedRecord_BuiltOnlyByTheTwoFactories()
    {
        var entry = EngineType(EntryTypeName);

        Assert.True(entry.IsSealed && IsRecord(entry), "BksIdempotencyEntry deve ser sealed record");
        Assert.Empty(entry.GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        var factories = entry.GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Where(method => method.ReturnType == entry && !method.IsSpecialName)
            .Select(method => method.Name)
            .Order();
        Assert.Equal(["Failed", "Succeeded"], factories);
    }

    [Fact]
    public void Succeeded_KeepsTheRawDataAndTheTransactionId()
    {
        var entry = Invoke("Succeeded", 42L, """{"id":1}""");

        Assert.Equal(true, Property(entry, "IsSuccess"));
        Assert.Equal(42L, Property(entry, "TransactionSeqLogId"));
        Assert.Equal("""{"id":1}""", Property(entry, "RawData"));
        Assert.Null(Property(entry, "Error"));
    }

    [Fact]
    public void Failed_KeepsTheError()
    {
        var error = new BksError(BksErrorType.Business, BksErrorOrigin.SqlBusiness, 62901, "recusa");

        var entry = Invoke("Failed", null, error);

        Assert.Equal(false, Property(entry, "IsSuccess"));
        Assert.Same(error, Property(entry, "Error"));
        Assert.Null(Property(entry, "RawData"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Succeeded_RefusesEmptyRawData(string rawData)
    {
        var exception = Assert.Throws<TargetInvocationException>(() => Invoke("Succeeded", 1L, rawData));

        Assert.IsAssignableFrom<ArgumentException>(exception.InnerException);
    }

    [Fact]
    public void Failed_RefusesNullError()
    {
        var exception = Assert.Throws<TargetInvocationException>(() => Invoke("Failed", 1L, null));

        Assert.IsType<ArgumentNullException>(exception.InnerException);
    }

    [Theory]
    [InlineData("IdempotencyCacheOutcomeTag", "bks.idempotency.cache.outcome")]
    [InlineData("IdempotencyReplayTag", "bks.idempotency.replay")]
    [InlineData("IdempotencyCacheHit", "hit")]
    [InlineData("IdempotencyCacheMiss", "miss")]
    [InlineData("IdempotencyCacheFailed", "failed")]
    public void Diagnostics_NamesTheCacheTelemetry(string name, string value)
    {
        var field = typeof(BksDiagnostics).GetField(name, BindingFlags.Public | BindingFlags.Static);

        Assert.True(field is { IsLiteral: true }, $"{name} não é constante de BksDiagnostics");
        Assert.Equal(value, field!.GetRawConstantValue());
    }

    public static Type EngineType(string name)
    {
        var type = typeof(BksError).Assembly.GetType(name);
        Assert.True(type is not null, $"{name} não existe");
        return type!;
    }

    private static object Invoke(string factory, long? transactionId, object? payload)
    {
        var method = EngineType(EntryTypeName).GetMethod(factory, BindingFlags.Public | BindingFlags.Static);
        Assert.True(method is not null, $"{factory} não existe");
        return method!.Invoke(null, [transactionId, payload])!;
    }

    private static object? Property(object target, string name) => target.GetType().GetProperty(name)!.GetValue(target);

    private static bool IsRecord(Type type) => type.GetMethod("<Clone>$") is not null;
}
