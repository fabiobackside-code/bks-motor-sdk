using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests;

public sealed class SessionAndCatalogTests(EngineFixture fixture)
{
    [Fact]
    public async Task DoisTenantsComAMesmaChaveNaoSeMisturam()
    {
        await using var one = await fixture.NewScenarioAsync();
        await using var two = await fixture.NewScenarioAsync();
        var results = await Task.WhenAll(Enumerable.Range(0, 20).SelectMany(index => new[] { one.DepositAsync("1", $"k{index}"), two.DepositAsync("2", $"k{index}") }));

        Assert.All(results, static result => Assert.False(result.Value!.IsReplay));
        Assert.Equal((120, 140), (await one.BalanceAsync(), await two.BalanceAsync()));

        await using var session = await two.OpenAsync();
        var ct = TestContext.Current.CancellationToken;
        Assert.Null((await session.FindTransactionAsync(BksTransactionLocator.ByCode(results[0].Value!.AuthorizationCode!.Value), ct)).Value);
        Assert.Equal("Succeeded", (await session.FindTransactionAsync(BksTransactionLocator.ByCode(results[1].Value!.AuthorizationCode!.Value), ct)).Value!.Status);
    }

    [Fact]
    public async Task IdentidadeDeOutroTenantNaoAbreSessao()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var result = await scenario.Engine.OpenSessionAsync(new() { TenantId = scenario.Tenant, UserId = "intruso", Channel = "app" }, TestContext.Current.CancellationToken);
        Assert.Equal(BksErrorCodes.IdentityMismatchTag, Assert.Single(result.Errors).Tag);
    }

    [Fact]
    public async Task UsuarioSemAcessoNaoExecuta()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        Assert.Equal(BksErrorCodes.AccessDeniedTag, Assert.Single((await scenario.DepositAsync("10", "k1", "semacesso")).Errors).Tag);
        Assert.Equal(100, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task VersaoUmEntraAtivaEADoisEsperaAAtivacao()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.DepositAsync("10", "k1");
        await scenario.RegisterAsync(2, "wallet.sptDepositDouble");
        await scenario.DepositAsync("10", "k2");
        Assert.Equal(120, await scenario.BalanceAsync());

        await fixture.RunAsync("CALL bks.spxCatalogActivate(@Code, 2)", new { scenario.Code });
        await scenario.DepositAsync("10", "k3");
        Assert.Equal(140, await scenario.BalanceAsync());

        await fixture.RunAsync("CALL bks.spxCatalogActivate(@Code, 1)", new { scenario.Code });
        await scenario.DepositAsync("10", "k4");
        Assert.Equal(150, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task CampoNovoDaVersaoDoisValeNaPrimeiraChamadaDepoisDaAtivacao()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.DepositAsync("10", "k1");
        await scenario.RegisterAsync(2, "wallet.sptDeposit", input: Scenario.InputLayout + ", note text(10)");
        await fixture.RunAsync("CALL bks.spxCatalogActivate(@Code, 2)", new { scenario.Code });
        Assert.True((await scenario.DepositAsync("0", "k2", json: """{"account":"001","amount":10,"note":"oi"}""")).IsSuccess);
    }

    [Fact]
    public async Task VersaoPublicadaNaoMudaERegistrarIgualNaoFalha()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.RegisterAsync(1, "wallet.sptDeposit");
        var failure = await Assert.ThrowsAsync<PostgresException>(() => scenario.RegisterAsync(1, "wallet.sptDepositDouble"));
        Assert.Equal("23505", failure.SqlState);
    }

    [Theory]
    [InlineData("wallet.sptWrong")]
    [InlineData("wallet.sptMissing")]
    public async Task ProcedureForaDaAssinaturaNaoEntraNoCatalogo(string procedure)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        Assert.Equal("42883", (await Assert.ThrowsAsync<PostgresException>(() => scenario.RegisterAsync(2, procedure))).SqlState);
    }

    [Fact]
    public async Task ConsultaNaoGravaLogENaoConsegueEscrever()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await fixture.RunAsync("""
            CALL bks.spxCatalogRegister('Q.' || @Code, 1, 'Query', 'wallet.sptBalance', bks.fcnLayout('account text(20)'), bks.fcnLayout('balance decimal'));
            CALL bks.spxCatalogRegister('W.' || @Code, 1, 'Query', 'wallet.sptDeposit', bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'));
            """, new { scenario.Code });
        await using var session = await scenario.OpenAsync();
        var ct = TestContext.Current.CancellationToken;

        var writing = await session.QueryAsync("W." + scenario.Code, BksPayload.Parse("""{"account":"001","amount":1}"""), ct);
        Assert.Contains("25006", Assert.Single(writing.Errors).Description, StringComparison.Ordinal);
        var reading = await session.QueryAsync("Q." + scenario.Code, BksPayload.Parse("""{"account":"001"}"""), ct);
        Assert.Equal("""{"balance": 100}""", reading.Value!.Output.Json);
        Assert.Equal(0, await scenario.LogCountAsync());

        Assert.Equal(BksErrorCodes.ModeMismatchTag, (await session.QueryAsync(scenario.Code, BksPayload.Parse("{}"), ct)).Errors[0].Tag);
        Assert.Equal(BksErrorCodes.CodeNotFoundTag, (await session.QueryAsync("NADA", BksPayload.Parse("{}"), ct)).Errors[0].Tag);
        Assert.True((await session.ExecuteAsync(scenario.Code, BksPayload.Parse("""{"account":"001","amount":1}"""), "k1", ct)).IsSuccess);
    }

    [Fact]
    public void RegistroIncompletoFalhaNaSubida()
    {
        var failure = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddBksEngine(static engine => engine.UsePostgreSql()));
        Assert.Contains("Tenants", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NenhumNomeDoEsquemaDoMotorTemSublinhado()
    {
        var names = await fixture.ReadAsync<string>("""
            SELECT string_agg(name, ', ') FROM (
                SELECT relname::text AS name FROM pg_class WHERE relnamespace = 'bks'::regnamespace
                UNION ALL SELECT attname FROM pg_attribute a JOIN pg_class c ON c.oid = a.attrelid WHERE c.relnamespace = 'bks'::regnamespace AND a.attnum > 0 AND c.relkind <> 'S'
                UNION ALL SELECT proname FROM pg_proc WHERE pronamespace = 'bks'::regnamespace
                UNION ALL SELECT unnest(proargnames) FROM pg_proc WHERE pronamespace = 'bks'::regnamespace
                UNION ALL SELECT conname FROM pg_constraint WHERE connamespace = 'bks'::regnamespace AND contype <> 'n') AS names
            WHERE name LIKE '%\_%'
            """);
        Assert.Null(names);
    }
}
