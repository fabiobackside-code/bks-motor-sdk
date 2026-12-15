using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Sessions.SessionTestKit;

namespace Bks.Engine.Tests.Sessions;

public sealed class SessionScopeTests
{
    private static ServiceProvider BuildWithProbes(CallLog log, bool withSecrets = true) =>
        Build(withSecrets ? Options() : OptionsWithoutSecrets(), services => services
            .AddSingleton(log)
            .AddScoped<ScopedProbe>()
            .AddBksIdentityResolver<ProbeIdentityResolver>(ServiceLifetime.Scoped)
            .AddBksReferenceDateProvider<ProbeDateProvider>(ServiceLifetime.Scoped));

    [Fact]
    public async Task EachSession_HasItsOwnScopedInstance()
    {
        var log = new CallLog();
        using var provider = BuildWithProbes(log);

        await using (var first = (await OpenAsync(provider)).Value!)
        await using (var second = (await OpenAsync(provider)).Value!)
        {
            Assert.Equal(4, log.Probes.Count);
            Assert.Same(log.Probes[0], log.Probes[1]);
            Assert.Same(log.Probes[2], log.Probes[3]);
            Assert.NotSame(log.Probes[0], log.Probes[2]);
        }
    }

    [Fact]
    public async Task Dispose_DisposesTheScope()
    {
        var log = new CallLog();
        using var provider = BuildWithProbes(log);

        await using (var session = (await OpenAsync(provider)).Value!)
        {
            Assert.Equal(0, log.Probes[0].Disposals);
        }

        Assert.Equal(1, log.Probes[0].Disposals);
    }

    [Fact]
    public async Task FailedOpen_DisposesTheScopeBeforeReturning()
    {
        var log = new CallLog();
        using var provider = BuildWithProbes(log, withSecrets: false);

        var result = await OpenAsync(provider);

        AssertFailure(result, BksErrorType.Infrastructure, 52001);
        Assert.Equal(1, log.Probes[0].Disposals);
    }

    [Fact]
    public async Task DisposeTwice_DisposesOnce()
    {
        var log = new CallLog();
        using var provider = BuildWithProbes(log);
        var session = (await OpenAsync(provider)).Value!;

        await session.DisposeAsync();
        await session.DisposeAsync();

        Assert.Equal(1, log.Probes[0].Disposals);
    }
}
