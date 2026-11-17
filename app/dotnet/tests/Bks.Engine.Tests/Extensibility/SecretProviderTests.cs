using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bks.Engine.Tests.Extensibility;

public sealed class SecretProviderTests
{
    private const string LocalConnection = "Host=localhost;Database=bks;Username=bks";

    private static IBksSecretProvider ProviderWith(BksEngineOptions options)
    {
        var services = new ServiceCollection();
        services.AddBksEngine(options);
        return services.BuildServiceProvider().GetRequiredService<IBksSecretProvider>();
    }

    private static BksEngineOptions OptionsWith(Dictionary<string, string> secrets) =>
        new() { TenantId = "acme", Secrets = secrets };

    [Fact]
    public async Task GetSecretAsync_ReturnsTheSecretByName()
    {
        var provider = ProviderWith(OptionsWith(new() { ["ApiKey"] = "k" }));

        var result = await provider.GetSecretAsync("ApiKey", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("k", result.Value!.Reveal());
    }

    [Fact]
    public async Task GetSecretAsync_MissingName_Fails52001()
    {
        var provider = ProviderWith(OptionsWith(new() { ["ApiKey"] = "k" }));

        var result = await provider.GetSecretAsync("Absent", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(BksErrorType.Infrastructure, result.Error!.Type);
        Assert.Equal(52001, result.Error.Code);
    }

    [Fact]
    public async Task GetConnectionStringAsync_UsesTheDefaultName()
    {
        var provider = ProviderWith(OptionsWith(new() { ["ConnectionString"] = LocalConnection }));

        var result = await provider.GetConnectionStringAsync(CancellationToken.None);

        Assert.Equal(LocalConnection, result.Value!.Reveal());
    }

    [Fact]
    public async Task GetConnectionStringAsync_UsesTheConfiguredName()
    {
        var options = OptionsWith(new() { ["Pg"] = LocalConnection }) with { ConnectionSecretName = "Pg" };

        var result = await ProviderWith(options).GetConnectionStringAsync(CancellationToken.None);

        Assert.Equal(LocalConnection, result.Value!.Reveal());
    }

    [Fact]
    public async Task GetConnectionStringAsync_OnlyAnotherName_Fails52001()
    {
        var provider = ProviderWith(OptionsWith(new() { ["Other"] = LocalConnection }));

        var result = await provider.GetConnectionStringAsync(CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(52001, result.Error!.Code);
        Assert.DoesNotContain(LocalConnection, result.Error.Message, System.StringComparison.Ordinal);
    }

    [Fact]
    public void AddBksSecretProvider_ReplacesTheDefault()
    {
        var services = new ServiceCollection();
        services.AddBksEngine(OptionsWith([])).AddBksSecretProvider<FixedSecretProvider>();

        var provider = services.BuildServiceProvider().GetRequiredService<IBksSecretProvider>();

        Assert.IsType<FixedSecretProvider>(provider);
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IBksSecretProvider));
    }

    [Fact]
    public void AddBksSecretProvider_KeepsTheDeclaredLifetime()
    {
        var services = new ServiceCollection();
        services.AddBksEngine(OptionsWith([])).AddBksSecretProvider<FixedSecretProvider>(ServiceLifetime.Scoped);

        var descriptor = services.Single(candidate => candidate.ServiceType == typeof(IBksSecretProvider));

        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    private sealed class FixedSecretProvider : IBksSecretProvider
    {
        public Task<BksResult<BksSecret>> GetSecretAsync(string name, CancellationToken ct) =>
            Task.FromResult(BksResult<BksSecret>.Success(new BksSecret("fixed")));

        public Task<BksResult<BksSecret>> GetConnectionStringAsync(CancellationToken ct) =>
            Task.FromResult(BksResult<BksSecret>.Success(new BksSecret(LocalConnection)));
    }
}
