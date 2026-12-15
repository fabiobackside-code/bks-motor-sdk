using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bks.Engine.Tests.Sessions;

internal static class SessionTestKit
{
    public const string LocalConnection = "Host=localhost;Database=bks;Username=bks";

    public static readonly BksRequestHeader ValidHeader = new("dev-1", "wallet", "u-1", null, null, null);

    public static BksEngineOptions Options(Dictionary<string, string>? secrets = null) =>
        new() { TenantId = "acme", Secrets = secrets ?? new() { ["ConnectionString"] = LocalConnection } };

    public static BksEngineOptions OptionsWithoutSecrets() => new() { TenantId = "acme" };

    public static ServiceProvider Build(BksEngineOptions options, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddBksEngine(options);
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }

    public static Task<BksResult<IBksSession>> OpenAsync(ServiceProvider provider, BksRequestHeader? header = null) =>
        OpenWithTokenAsync(provider, TestContext.Current.CancellationToken, header);

    public static Task<BksResult<IBksSession>> OpenWithTokenAsync(
        ServiceProvider provider,
        CancellationToken ct,
        BksRequestHeader? header = null) =>
        provider.GetRequiredService<IBksSessionFactory>().OpenAsync(header ?? ValidHeader, ct);

    public static void AssertFailure(
        BksResult<IBksSession> result,
        BksErrorType type,
        int code,
        int reportableCode = 60999,
        string reportableMessage = "Transação não concluída")
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal(type, result.Errors[0].Type);
        Assert.Equal(code, result.Errors[0].Code);
        Assert.Equal(BksErrorType.Business, result.Errors[1].Type);
        Assert.Equal(reportableCode, result.Errors[1].Code);
        Assert.Equal(reportableMessage, result.Errors[1].Message);
    }
}
