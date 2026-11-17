using System;
using Bks.Engine.Hosting;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Xunit;

namespace Bks.Engine.Tests.Hosting;

public sealed class AddBksEngineTests
{
    private static readonly BksEngineOptions Valid = new() { TenantId = "acme" };

    public static TheoryData<BksEngineOptions, string> InvalidOptions => new()
    {
        { Valid with { TenantId = "" }, nameof(BksEngineOptions.TenantId) },
        { Valid with { TenantId = "   " }, nameof(BksEngineOptions.TenantId) },
        { Valid with { ExecutionTimeout = TimeSpan.Zero }, nameof(BksEngineOptions.ExecutionTimeout) },
        { Valid with { ExecutionTimeout = TimeSpan.FromSeconds(-1) }, nameof(BksEngineOptions.ExecutionTimeout) },
        { Valid with { DefaultFailureCode = 59999 }, nameof(BksEngineOptions.DefaultFailureCode) },
        { Valid with { DefaultFailureCode = 70000 }, nameof(BksEngineOptions.DefaultFailureCode) },
        { Valid with { Database = (BksDatabase)99 }, nameof(BksEngineOptions.Database) },
        { Valid with { ConnectionSecretName = "" }, nameof(BksEngineOptions.ConnectionSecretName) },
        { Valid with { DefaultFailureMessage = "" }, nameof(BksEngineOptions.DefaultFailureMessage) },
    };

    [Theory]
    [MemberData(nameof(InvalidOptions))]
    public void Rejects_InvalidOptions_NamingTheProperty(BksEngineOptions options, string property)
    {
        var services = new ServiceCollection();

        var exception = Assert.Throws<BksCompositionException>(() => services.AddBksEngine(options));

        Assert.Contains(property, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Rejects_SecondCall_OnTheSameCollection()
    {
        var services = new ServiceCollection();
        services.AddBksEngine(Valid);

        Assert.Throws<BksCompositionException>(() => services.AddBksEngine(Valid));
    }

    [Fact]
    public void Accepts_ValidOptions()
    {
        var services = new ServiceCollection();

        services.AddBksEngine(Valid);

        Assert.NotEmpty(services);
    }

    [Fact]
    public void CreatesNoTelemetryProvider()
    {
        var services = new ServiceCollection();
        services.AddBksEngine(Valid);

        using var provider = services.BuildServiceProvider();

        Assert.Null(provider.GetService<TracerProvider>());
        Assert.Null(provider.GetService<MeterProvider>());
    }
}
