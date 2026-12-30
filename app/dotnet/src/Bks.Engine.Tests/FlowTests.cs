using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Adapters.Outbound.Database.PostgreSql;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bks.Engine.Tests;

/// <summary>Os fluxos da procedure no template: tudo numa chamada, validar antes e executar depois, ou preparar e decidir.</summary>
public sealed class FlowTests(EngineFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private const string Pay = """{"account":"001","amount":10,"reason":null}""";

    [Fact]
    public async Task DepositoFazUmaIdaAoBancoSemContarOCatalogo()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var calls = new CountingDatabaseFactory();
        await using (var counted = await CountedAsync(scenario, calls))
        {
            var payload = BksPayload.Parse("""{"account":"001","amount":5}""");
            Assert.True((await counted.Session.ExecuteAsync(scenario.Code, payload, "k1", Ct)).IsSuccess);
            calls.Seen.Clear();

            Assert.True((await counted.Session.ExecuteAsync(scenario.Code, payload, "k2", Ct)).IsSuccess);
            Assert.Equal(new[] { "RunAsync" }, calls.Seen);
        }

        Assert.Equal(110, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task DecisaoLeOLogEFazUmaChamadaSo()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var code = await TwoPhaseAsync(scenario);
        var calls = new CountingDatabaseFactory();
        await using (var counted = await CountedAsync(scenario, calls))
        {
            var id = (await counted.Session.PrepareAsync(code, BksPayload.Parse(Pay), "k1", Ct)).Value!.AuthorizationCode!.Value;
            calls.Seen.Clear();

            Assert.True((await counted.Session.ConfirmAsync(BksTransactionLocator.ByCode(id), BksPayload.Parse(Pay), Ct)).IsSuccess);
            Assert.Equal("FindLogAsync", calls.Seen.First());
            Assert.Single(calls.Seen, static name => name == "RunAsync");
            Assert.DoesNotContain("BeginAsync", calls.Seen);
        }

        Assert.Equal((90m, 0m), await AccountAsync(scenario));
    }

    [Fact]
    public async Task ExecutarADeDuasFasesFazOFluxoInteiro()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var code = await TwoPhaseAsync(scenario);
        await using var session = await scenario.OpenAsync();
        var result = await session.ExecuteAsync(code, BksPayload.Parse(Pay), "k1", Ct);

        Assert.Equal((BksTransactionStatus.Succeeded, false), (result.Value!.Status, result.Value.IsReplay));
        Assert.Contains("\"Single\"", result.Value.Output.Json);
        Assert.Equal((90m, 0m), await AccountAsync(scenario));
        var log = (await session.FindTransactionAsync(BksTransactionLocator.ByCode(result.Value.AuthorizationCode!.Value), Ct)).Value!;
        Assert.Equal(("Succeeded", null), (log.Status, log.Decision));
        var decided = await session.ConfirmAsync(BksTransactionLocator.ByCode(result.Value.AuthorizationCode.Value), BksPayload.Parse(Pay), Ct);
        Assert.Equal(BksErrorCodes.TwoPhaseNotPreparedTag, Assert.Single(decided.Errors).Tag);
    }

    [Fact]
    public async Task AMesmaTransacaoNosTresFluxos()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var code = await TwoPhaseAsync(scenario);
        await using var session = await scenario.OpenAsync();

        var single = await session.ExecuteAsync(code, BksPayload.Parse(Pay), "single", Ct);
        Assert.True((await session.ValidateAsync(code, BksPayload.Parse(Pay), Ct)).IsSuccess);
        var validated = await session.ExecuteAsync(code, BksPayload.Parse(Pay), "validated", Ct);
        var prepared = await session.PrepareAsync(code, BksPayload.Parse(Pay), "prepared", Ct);
        Assert.Equal((80m, 10m), await AccountAsync(scenario));
        var confirmed = await session.ConfirmAsync(BksTransactionLocator.ByKey("prepared"), BksPayload.Parse(Pay), Ct);

        Assert.Equal(
            [BksTransactionStatus.Succeeded, BksTransactionStatus.Succeeded, BksTransactionStatus.Prepared, BksTransactionStatus.Succeeded],
            new[] { single, validated, prepared, confirmed }.Select(static result => result.Value!.Status));
        Assert.Equal((70m, 0m), await AccountAsync(scenario));
        Assert.Equal(3, await scenario.LogCountAsync());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AMesmaChaveEmOutroFluxoEConflito(bool prepareFirst)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var code = await TwoPhaseAsync(scenario);
        await using var session = await scenario.OpenAsync();
        var payload = BksPayload.Parse(Pay);

        var first = prepareFirst ? await session.PrepareAsync(code, payload, "k1", Ct) : await session.ExecuteAsync(code, payload, "k1", Ct);
        var second = prepareFirst ? await session.ExecuteAsync(code, payload, "k1", Ct) : await session.PrepareAsync(code, payload, "k1", Ct);

        Assert.True(first.IsSuccess);
        Assert.Equal(BksErrorCodes.KeyConflictTag, Assert.Single(second.Errors).Tag);
        Assert.Equal(prepareFirst ? (100m, 10m) : (90m, 0m), await AccountAsync(scenario));
    }

    [Fact]
    public async Task ReenvioDaPreparacaoDevolveAPrimeira()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var code = await TwoPhaseAsync(scenario);
        await using var session = await scenario.OpenAsync();
        var first = await session.PrepareAsync(code, BksPayload.Parse(Pay), "k1", Ct);
        var again = await session.PrepareAsync(code, BksPayload.Parse(Pay), "k1", Ct);

        Assert.Equal((first.Value!.AuthorizationCode, BksTransactionStatus.Prepared, true), (again.Value!.AuthorizationCode, again.Value.Status, again.Value.IsReplay));
        Assert.Equal((100m, 10m), await AccountAsync(scenario));
    }

    [Fact]
    public async Task PrepararAFaseUnicaEModoErrado()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await using var session = await scenario.OpenAsync();
        var result = await session.PrepareAsync(scenario.Code, BksPayload.Parse("""{"account":"001","amount":20}"""), "k1", Ct);

        Assert.Equal(BksErrorCodes.ModeMismatchTag, Assert.Single(result.Errors).Tag);
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Fact]
    public async Task ExecutarADeDuasFasesComProcessamentoEmCodigoERecusado()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code + Scenario.Pay, static t => t.Step<Passthrough>()));
        var code = await TwoPhaseAsync(scenario, requiresCode: true);
        await using var session = await scenario.OpenAsync();
        var result = await session.ExecuteAsync(code, BksPayload.Parse(Pay), "k1", Ct);

        Assert.Equal(BksErrorCodes.NotSupported, Assert.Single(result.Errors).Code);
        Assert.True((await session.PrepareAsync(code, BksPayload.Parse(Pay), "k1", Ct)).IsSuccess);
        Assert.Equal((100m, 10m), await AccountAsync(scenario));
    }

    [Fact]
    public async Task ValidarNaoGravaNadaENaoDaNumero()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await using var session = await scenario.OpenAsync();
        var result = await session.ValidateAsync(scenario.Code, BksPayload.Parse("""{"account":"001","amount":20}"""), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal((null, false), (result.Value!.AuthorizationCode, result.Value.IsReplay));
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Fact]
    public async Task ValidacaoRecusadaNaoDeixaLog()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await using var session = await scenario.OpenAsync();
        var result = await session.ValidateAsync(scenario.Code, BksPayload.Parse("""{"account":"001","amount":2000}"""), Ct);

        var error = Assert.Single(result.Errors);
        Assert.Equal((BksErrorKind.Business, "AMOUNT.LIMIT", "wallet.sptDeposit"), (error.Kind, error.Tag, error.Source));
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Fact]
    public async Task ExecutarDepoisDeValidarConfereDeNovoOSaldo()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.RegisterAsync(2, "wallet.sptReserve");
        await fixture.RunAsync("CALL bks.spxCatalogActivate(@Code, 2)", new { scenario.Code });
        await using var session = await scenario.OpenAsync();

        Assert.True((await session.ValidateAsync(scenario.Code, BksPayload.Parse("""{"account":"001","amount":100}"""), Ct)).IsSuccess);
        Assert.True((await session.ExecuteAsync(scenario.Code, BksPayload.Parse("""{"account":"001","amount":60}"""), "k1", Ct)).IsSuccess);
        var late = await session.ExecuteAsync(scenario.Code, BksPayload.Parse("""{"account":"001","amount":100}"""), "k2", Ct);

        Assert.Equal("BALANCE.INSUFFICIENT", Assert.Single(late.Errors).Tag);
        Assert.Equal(40m, await scenario.BalanceAsync());
        Assert.Equal(0m, await fixture.ReadAsync<decimal>("SELECT blocked FROM wallet.account WHERE tenantId = @Tenant", new { scenario.Tenant }));
    }

    [Fact]
    public async Task ValidarTransacaoComEtapaDeProcessamentoEmCodigoERecusado()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<Passthrough>()));
        await scenario.UseCodeAsync();
        await using var session = await scenario.OpenAsync();
        var result = await session.ValidateAsync(scenario.Code, BksPayload.Parse("""{"account":"001","amount":20}"""), Ct);

        Assert.Equal(BksErrorCodes.NotSupported, Assert.Single(result.Errors).Code);
        Assert.Equal(0, await scenario.LogCountAsync());
    }

    private async Task<int> TwoPhaseAsync(Scenario scenario, bool requiresCode = false)
    {
        var code = scenario.Code + Scenario.Pay;
        await fixture.RunAsync(
            "CALL bks.spxCatalogRegister(@code, 'CARD.PAYMENT', 1, 'TwoPhase', 'wallet.sptReserve', bks.fcnLayout('account text(20), amount decimal, reason text(20) optional'), bks.fcnLayout('balance decimal, blocked decimal, phase text'), pRequiresCode => @requiresCode)",
            new { code, requiresCode });
        return code;
    }

    private async Task<(decimal Balance, decimal Blocked)> AccountAsync(Scenario scenario) => (
        await fixture.ReadAsync<decimal>("SELECT balance FROM wallet.account WHERE tenantId = @Tenant", new { scenario.Tenant }),
        await fixture.ReadAsync<decimal>("SELECT blocked FROM wallet.account WHERE tenantId = @Tenant", new { scenario.Tenant }));

    private async Task<Counted> CountedAsync(Scenario scenario, CountingDatabaseFactory calls)
    {
        var services = new ServiceCollection()
            .AddSingleton(new TestDatabase(fixture.ConnectionString))
            .AddSingleton<IEngineDatabaseFactory>(calls)
            .AddBksEngine(static builder => builder.UsePostgreSql().Tenants<TestTenants>().Identity<TestIdentity>().Authorization<TestAuthorizer>())
            .BuildServiceProvider();
        var session = (await services.GetRequiredService<IBksEngine>()
            .OpenSessionAsync(new BksSessionRequest { TenantId = scenario.Tenant, UserId = "ana", Channel = "app" }, Ct)).Value!;
        return new(services, session);
    }

    private sealed record Counted(ServiceProvider Services, IBksSession Session) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            await Session.DisposeAsync();
            await Services.DisposeAsync();
        }
    }

    private sealed class Passthrough : BksProcessingStep
    {
        public override Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct) => context.CallProcedureAsync(ct);
    }

    /// <summary>Anota cada ida ao banco pelo nome do método da porta.</summary>
    private sealed class CountingDatabaseFactory : IEngineDatabaseFactory, IAsyncDisposable
    {
        private readonly PostgreSqlDatabaseFactory inner = new();

        public ConcurrentQueue<string> Seen { get; } = new();

        public IEngineDatabase For(BksSecret connectionString) => new CountingDatabase(inner.For(connectionString), Seen);

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }

    private sealed class CountingDatabase(IEngineDatabase inner, ConcurrentQueue<string> seen) : IEngineDatabase
    {
        public string Name => inner.Name;

        public Task<CatalogEntry?> ReadCatalogAsync(int code, CancellationToken ct) => Seen(nameof(ReadCatalogAsync), inner.ReadCatalogAsync(code, ct));

        public Task<CatalogEntry?> ReadCatalogVersionAsync(int code, int version, CancellationToken ct) =>
            Seen(nameof(ReadCatalogVersionAsync), inner.ReadCatalogVersionAsync(code, version, ct));

        public Task<IReadOnlyList<BksPreparedEntry>> ListPreparedAsync(string tenantId, int limit, CancellationToken ct) =>
            Seen(nameof(ListPreparedAsync), inner.ListPreparedAsync(tenantId, limit, ct));

        public Task<BksProcedureReply> QueryAsync(ProcedureCall call, CancellationToken ct) => Seen(nameof(QueryAsync), inner.QueryAsync(call, ct));

        public Task<IEngineTransaction> BeginAsync(CancellationToken ct) => Seen(nameof(BeginAsync), inner.BeginAsync(ct));

        public Task<RunReply> RunAsync(RunCall call, CancellationToken ct) => Seen(nameof(RunAsync), inner.RunAsync(call, ct));

        public Task<BksLogEntry?> FindLogAsync(string tenantId, string channel, BksTransactionLocator target, CancellationToken ct) =>
            Seen(nameof(FindLogAsync), inner.FindLogAsync(tenantId, channel, target, ct));

        private Task<T> Seen<T>(string name, Task<T> call)
        {
            seen.Enqueue(name);
            return call;
        }
    }
}
