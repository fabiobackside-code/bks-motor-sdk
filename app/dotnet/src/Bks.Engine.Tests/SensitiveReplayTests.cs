using System;
using System.Threading.Tasks;
using Xunit;

namespace Bks.Engine.Tests;

public sealed class SensitiveReplayTests(EngineFixture fixture)
{
    private const string WithPin = """{"account":"001","amount":10,"pin":"123456"}""";
    private const string OtherPin = """{"account":"001","amount":10,"pin":"654321"}""";

    [Fact]
    public async Task GravacaoGuardaOHmacENuncaOValor()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        Assert.True((await scenario.DepositAsync("10", "k1", json: WithPin)).IsSuccess);

        var row = await fixture.ReadAsync<string>(
            "SELECT to_jsonb(l)::text FROM bks.transactionLog AS l WHERE l.tenantId = @Tenant", new { scenario.Tenant });
        var digest = await fixture.ReadAsync<string>(
            "SELECT sensitiveDigest FROM bks.transactionLog WHERE tenantId = @Tenant", new { scenario.Tenant });
        Assert.DoesNotContain("123456", row, StringComparison.Ordinal);
        Assert.Matches("^[0-9a-f]{64}$", digest);
    }

    [Fact]
    public async Task ReenvioComOMesmoPinDevolveAPrimeiraResposta()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.DepositAsync("10", "k1", json: WithPin);
        var replay = await scenario.DepositAsync("10", "k1", json: WithPin);

        Assert.True(replay.Value!.IsReplay);
        Assert.Equal(110, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task ReenvioComOutroPinEConflitoDeChave()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.DepositAsync("10", "k1", json: WithPin);
        var other = await scenario.DepositAsync("10", "k1", json: OtherPin);

        Assert.Equal(BksErrorCodes.KeyConflict, Assert.Single(other.Errors).Code);
        Assert.Equal(110, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task TenantSemChaveRecusaTransacaoComCampoSensivelAntesDoBanco()
    {
        await using var scenario = await fixture.NewScenarioAsync(withSensitiveKey: false);
        var refused = await scenario.DepositAsync("10", "k1", json: WithPin);

        Assert.Equal(BksErrorCodes.SensitiveKeyMissing, Assert.Single(refused.Errors).Code);
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Fact]
    public async Task TenantSemChaveGravaTransacaoSemCampoSensivel()
    {
        await using var scenario = await fixture.NewScenarioAsync(withSensitiveKey: false);
        await scenario.RegisterAsync(2, "wallet.sptDeposit", input: "account text(20), amount decimal");
        await fixture.RunAsync("CALL bks.spxCatalogActivate(@Code, 2)", new { scenario.Code });

        Assert.True((await scenario.DepositAsync("10", "k1")).IsSuccess);
    }

    [Fact]
    public async Task OMesmoPinEmTransacoesDiferentesDoMesmoTenantDaHmacDiferentes()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.DepositAsync("10", "k1", json: WithPin);
        await scenario.DepositAsync("10", "k2", "bia", json: WithPin);

        var digests = await fixture.ReadAsync<long>(
            "SELECT count(DISTINCT sensitiveDigest) FROM bks.transactionLog WHERE tenantId = @Tenant", new { scenario.Tenant });
        Assert.Equal(2, digests);
    }

    [Fact]
    public async Task TenantsDiferentesDaoHmacDiferentesParaOMesmoPin()
    {
        await using var first = await fixture.NewScenarioAsync();
        await using var second = await fixture.NewScenarioAsync();
        await first.DepositAsync("10", "k1", json: WithPin);
        await second.DepositAsync("10", "k1", json: WithPin);

        const string Sql = "SELECT sensitiveDigest FROM bks.transactionLog WHERE tenantId = @Tenant";
        Assert.NotEqual(
            await fixture.ReadAsync<string>(Sql, new { first.Tenant }),
            await fixture.ReadAsync<string>(Sql, new { second.Tenant }));
    }
}
