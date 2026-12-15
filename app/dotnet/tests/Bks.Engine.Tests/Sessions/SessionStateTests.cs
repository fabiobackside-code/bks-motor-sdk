using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Internal.Session;
using Bks.Engine.Sessions.Results;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Sessions.SessionTestKit;

namespace Bks.Engine.Tests.Sessions;

public sealed class SessionStateTests
{
    [Fact]
    public async Task Session_KeepsTheHeaderItWasOpenedWith()
    {
        using var provider = Build(Options());

        await using var session = await OpenSessionAsync(provider);

        Assert.Equal(ValidHeader, session.Header);
        Assert.Equal("dev-1", session.Header.DeviceId);
    }

    [Fact]
    public async Task Connection_IsNotOpened_UntilSomeoneAsksForIt()
    {
        var connector = new CountingConnector();
        using var provider = Build(Options(), services => services.AddSingleton<IDatabaseConnector>(connector));

        await using var session = await OpenSessionAsync(provider);

        Assert.Equal(0, connector.Opened);
        Assert.False(session.Connection.IsOpen);
    }

    [Fact]
    public async Task Connection_OpensOnce_AndClosesOnDispose()
    {
        var connector = new CountingConnector();
        using var provider = Build(Options(), services => services.AddSingleton<IDatabaseConnector>(connector));
        var session = await OpenSessionAsync(provider);

        var first = await session.Connection.GetAsync(TestContext.Current.CancellationToken);
        var second = await session.Connection.GetAsync(TestContext.Current.CancellationToken);
        await session.DisposeAsync();

        Assert.Same(first.Value, second.Value);
        Assert.Equal(1, connector.Opened);
        Assert.Equal(1, connector.Closed);
    }

    [Fact]
    public async Task InFlightMark_IsNotTakenTwice_UntilReleased()
    {
        using var provider = Build(Options());
        await using var session = await OpenSessionAsync(provider);

        Assert.True(session.TryEnter());
        Assert.False(session.TryEnter());
        session.Exit();
        Assert.True(session.TryEnter());
    }

    private static async Task<BksSession> OpenSessionAsync(ServiceProvider provider)
    {
        var opened = await OpenAsync(provider);
        Assert.True(opened.IsSuccess);
        return Assert.IsType<BksSession>(opened.Value);
    }

    private sealed class CountingConnector : IDatabaseConnector
    {
        public int Opened { get; private set; }

        public int Closed { get; private set; }

        public Task<BksResult<IDatabaseConnection>> OpenAsync(BksSecret connectionString, CancellationToken ct)
        {
            Opened++;
            return Task.FromResult(BksResult<IDatabaseConnection>.Success(new CountingConnection(this)));
        }

        private sealed class CountingConnection(CountingConnector owner) : IDatabaseConnection
        {
            public ValueTask DisposeAsync()
            {
                owner.Closed++;
                return ValueTask.CompletedTask;
            }
        }
    }
}
