using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Adapters.Outbound.Database.PostgreSql;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bks.Engine.Tests;

/// <summary>Os fluxos da procedure no template: tudo numa chamada, ou validar antes e executar depois.</summary>
public sealed class FlowTests(EngineFixture fixture)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DepositoFazUmaIdaAoBancoSemContarOCatalogo()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var calls = new CountingDatabaseFactory();
        var services = new ServiceCollection()
            .AddSingleton(new TestDatabase(fixture.ConnectionString))
            .AddSingleton<IEngineDatabaseFactory>(calls)
            .AddBksEngine(static builder => builder.UsePostgreSql().Tenants<TestTenants>().Identity<TestIdentity>().Authorization<TestAuthorizer>())
            .BuildServiceProvider();
        await using (services)
        {
            var session = (await services.GetRequiredService<IBksEngine>()
                .OpenSessionAsync(new BksSessionRequest { TenantId = scenario.Tenant, UserId = "ana", Channel = "app" }, Ct)).Value!;
            await using (session)
            {
                var payload = BksPayload.Parse("""{"account":"001","amount":5}""");
                Assert.True((await session.ExecuteAsync(scenario.Code, payload, "k1", Ct)).IsSuccess);
                calls.Seen.Clear();

                Assert.True((await session.ExecuteAsync(scenario.Code, payload, "k2", Ct)).IsSuccess);
                Assert.Equal(new[] { "RunAsync" }, calls.Seen);
            }
        }

        Assert.Equal(110, await scenario.BalanceAsync());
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
