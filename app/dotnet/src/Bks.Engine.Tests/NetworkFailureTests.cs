using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests;

/// <summary>A rede cai no meio da CALL: o motor responde que não sabe, e o reenvio com a mesma chave traz o desfecho.</summary>
public sealed class NetworkFailureTests(EngineFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CorteDuranteACallDeixaAProcedureTerminarEOReenvioEsperaPorEla()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await using var proxy = Proxy();
        await using var engine = Engine(proxy, scenario);
        await using var session = await engine.OpenAsync(scenario);

        var running = session.ExecuteAsync(scenario.Code, Deposit(15), "k1", Ct);
        await WaitForAsync(async () => await fixture.ReadAsync<int>(
            "SELECT count(*) FROM pg_stat_activity WHERE application_name = @Tenant AND wait_event = 'PgSleep'", new { scenario.Tenant }) == 1);
        Assert.Null(await StatusAsync(scenario, "k1"));
        proxy.Cut();
        var cut = await running;

        Assert.Equal(BksErrorCodes.OutcomeUnknownTag, Assert.Single(cut.Errors).Tag);
        await AssertReplayAsync(scenario, 15);
    }

    [Fact]
    public async Task RespostaPerdidaDepoisDoCommitEDuvidaEOReenvioDevolveAGravada()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await using var proxy = Proxy();
        await using var engine = Engine(proxy, scenario);
        await using var session = await engine.OpenAsync(scenario);
        Assert.True((await session.ValidateAsync(scenario.Code, Deposit(5), Ct)).IsSuccess);

        proxy.DropReplies();
        var running = session.ExecuteAsync(scenario.Code, Deposit(5), "k1", Ct);
        await WaitForAsync(async () => await StatusAsync(scenario, "k1") == "Succeeded");
        proxy.Cut();
        var lost = await running;

        Assert.Equal(BksErrorCodes.OutcomeUnknownTag, Assert.Single(lost.Errors).Tag);
        await AssertReplayAsync(scenario, 5);
    }

    [Fact]
    public async Task TempoEsgotadoComATransacaoGravadaEDuvidaEOReenvioDevolveAGravada()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.RegisterAsync(2, "wallet.sptDeposit", timeoutSeconds: 1);
        await fixture.RunAsync("CALL bks.spxCatalogActivate(@Code, 2)", new { scenario.Code });
        await using var proxy = Proxy();
        await using var engine = Engine(proxy, scenario);
        await using var session = await engine.OpenAsync(scenario);
        Assert.True((await session.ValidateAsync(scenario.Code, Deposit(5), Ct)).IsSuccess);

        proxy.DropReplies();
        var clock = Stopwatch.StartNew();
        var late = await session.ExecuteAsync(scenario.Code, Deposit(5), "k1", Ct);

        Assert.Equal(BksErrorCodes.OutcomeUnknownTag, Assert.Single(late.Errors).Tag);
        Assert.InRange(clock.Elapsed, TimeSpan.FromSeconds(6), TimeSpan.FromSeconds(12));
        Assert.Equal("Succeeded", await StatusAsync(scenario, "k1"));
        await AssertReplayAsync(scenario, 5);
    }

    private static BksPayload Deposit(int amount) => BksPayload.Parse($$"""{"account":"001","amount":{{amount}}}""");

    private static async Task AssertReplayAsync(Scenario scenario, int amount)
    {
        var again = await scenario.DepositAsync(amount.ToString(System.Globalization.CultureInfo.InvariantCulture), "k1");

        Assert.Equal((BksTransactionStatus.Succeeded, true), (again.Value!.Status, again.Value.IsReplay));
        Assert.Equal((100m + amount, 1), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    private Task<string?> StatusAsync(Scenario scenario, string key) => fixture.ReadAsync<string?>(
        "SELECT status FROM bks.transactionLog WHERE tenantId = @Tenant AND idempotencyKey = @key", new { scenario.Tenant, key });

    private static async Task WaitForAsync(Func<Task<bool>> done)
    {
        var clock = Stopwatch.StartNew();
        while (!await done())
        {
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(20), "o banco não chegou ao estado esperado");
            await Task.Delay(50, Ct);
        }
    }

    private TcpProxy Proxy()
    {
        var target = new NpgsqlConnectionStringBuilder(fixture.ConnectionString);
        return new TcpProxy(target.Host!, target.Port);
    }

    private ProxiedEngine Engine(TcpProxy proxy, Scenario scenario)
    {
        var through = new NpgsqlConnectionStringBuilder(fixture.ConnectionString) { Host = "127.0.0.1", Port = proxy.Port, ApplicationName = scenario.Tenant }.ConnectionString;
        return new(new ServiceCollection()
            .AddSingleton(new TestDatabase(through))
            .AddBksEngine(static builder => builder.UsePostgreSql().Tenants<TestTenants>().Identity<TestIdentity>().Authorization<TestAuthorizer>())
            .BuildServiceProvider());
    }

    private sealed class ProxiedEngine(ServiceProvider services) : IAsyncDisposable
    {
        public async Task<IBksSession> OpenAsync(Scenario scenario) => (await services.GetRequiredService<IBksEngine>()
            .OpenSessionAsync(new BksSessionRequest { TenantId = scenario.Tenant, UserId = "ana", Channel = "app" }, Ct)).Value!;

        public ValueTask DisposeAsync() => services.DisposeAsync();
    }
}
