using System;
using System.Linq;
using System.Reflection;
using Bks.Engine.Hosting;
using Bks.Engine.Tests.Extensibility;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bks.Engine.Tests.Hosting;

public sealed class IdempotencyCacheRegistrationTests
{
    [Fact]
    public void Register_TwiceOnTheSameCollection_IsACompositionFailure()
    {
        var services = new ServiceCollection();
        Register(services, critical: false);

        var exception = Assert.Throws<TargetInvocationException>(() => Register(services, critical: true));

        Assert.IsType<BksCompositionException>(exception.InnerException);
    }

    [Fact]
    public void Register_AddsTheCachePort()
    {
        var services = new ServiceCollection();

        Register(services, critical: false);

        Assert.Contains(services, descriptor => descriptor.ServiceType == CacheType());
    }

    [Fact]
    public void Register_DefaultsToNotCritical()
    {
        var method = AddMethod();

        var critical = Assert.Single(method.GetParameters(), parameter => parameter.ParameterType == typeof(bool));
        Assert.Equal("critical", critical.Name);
        Assert.Equal(false, critical.DefaultValue);
    }

    [Fact]
    public void WithoutRegistration_NoCachePortIsComposed()
    {
        var services = new ServiceCollection();

        services.AddBksEngine(new BksEngineOptions { TenantId = "acme" });

        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == CacheType());
    }

    private static void Register(IServiceCollection services, bool critical)
    {
        var adapter = DispatchProxyOf(CacheType());
        AddMethod().MakeGenericMethod(adapter).Invoke(null, [services, critical]);
    }

    private static MethodInfo AddMethod()
    {
        var method = typeof(BksEngineServiceCollectionExtensions).GetMethods(BindingFlags.Public | BindingFlags.Static)
            .SingleOrDefault(candidate => candidate.Name == "AddBksIdempotencyCache");
        Assert.True(method is not null, "AddBksIdempotencyCache não existe");
        return method!;
    }

    private static Type CacheType() => IdempotencyCacheShapeTests.EngineType(IdempotencyCacheShapeTests.CacheTypeName);

    private static Type DispatchProxyOf(Type port) =>
        DispatchProxy.Create(port, typeof(NoCallProxy)).GetType();

    /// <summary>Adaptador de cache que só existe para o registro; nenhuma chamada o alcança.</summary>
    public class NoCallProxy : DispatchProxy
    {
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) =>
            throw new InvalidOperationException("O registro não chama o cache.");
    }
}
