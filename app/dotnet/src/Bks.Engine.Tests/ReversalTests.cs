using System.Threading.Tasks;
using Xunit;

namespace Bks.Engine.Tests;

public sealed class ReversalTests(EngineFixture fixture)
{
    [Fact]
    public async Task EstornoDesfazOEfeitoERecebeONumeroDaOriginal()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var original = (await scenario.DepositAsync("10", "k1")).Value!.AuthorizationCode!.Value;
        var result = await ReverseAsync(scenario, original, "r1");

        Assert.Empty(result.Errors);
        Assert.Contains($"\"reverses\": {original}", result.Value!.Output.Json);
        Assert.Equal(100, await scenario.BalanceAsync());
        await using var session = await scenario.OpenAsync();
        var log = (await session.FindTransactionAsync(BksTransactionLocator.ByCode(result.Value.AuthorizationCode!.Value), TestContext.Current.CancellationToken)).Value!;
        Assert.Equal(original, log.ReversesAuthorizationCode);
    }

    [Fact]
    public async Task SegundoEstornoComOutraChaveERecusado()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var original = (await scenario.DepositAsync("10", "k1")).Value!.AuthorizationCode!.Value;
        await ReverseAsync(scenario, original, "r1");
        var second = await ReverseAsync(scenario, original, "r2");

        Assert.Equal((BksErrorKind.System, BksErrorCodes.ReversalAlreadyReversedTag), (second.Errors[0].Kind, second.Errors[0].Tag));
        Assert.Equal(100, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task ReenvioDoEstornoDevolveAPrimeiraResposta()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var original = (await scenario.DepositAsync("10", "k1")).Value!.AuthorizationCode!.Value;
        var first = await ReverseAsync(scenario, original, "r1");
        var again = await ReverseAsync(scenario, original, "r1");

        Assert.True(again.Value!.IsReplay);
        Assert.Equal(first.Value!.AuthorizationCode, again.Value.AuthorizationCode);
        Assert.Equal(100, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task OriginalDeOutroTenantDeOutroCodigoOuRecusadaNaoEstorna()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await using var other = await fixture.NewScenarioAsync();
        var foreign = (await other.DepositAsync("10", "k1")).Value!.AuthorizationCode!.Value;
        await scenario.DepositAsync("5000", "k2");
        var refused = await fixture.ReadAsync<long>(
            "SELECT authorizationCode FROM bks.transactionLog WHERE tenantId = @Tenant AND status = 'Refused'", new { scenario.Tenant });

        Assert.Equal(BksErrorCodes.ReversalOriginalNotFoundTag, (await ReverseAsync(scenario, foreign, "r1")).Errors[0].Tag);
        Assert.Equal(BksErrorCodes.ReversalOriginalNotConfirmedTag, (await ReverseAsync(scenario, refused, "r2")).Errors[0].Tag);
        Assert.Equal(110, await other.BalanceAsync());

        var deposit = (await scenario.DepositAsync("10", "k3")).Value!.AuthorizationCode!.Value;
        var reversal = (await ReverseAsync(scenario, deposit, "r3")).Value!.AuthorizationCode!.Value;
        Assert.Equal(BksErrorCodes.ReversalOriginalNotFoundTag, (await ReverseAsync(scenario, reversal, "r4")).Errors[0].Tag);
    }

    [Fact]
    public async Task CodigoDeEstornoSoRodaPorReverseAsync()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var reversal = await ReversalCodeAsync(scenario);
        var original = (await scenario.DepositAsync("10", "k1")).Value!.AuthorizationCode!.Value;
        await using var session = await scenario.OpenAsync();

        var asExecute = await session.ExecuteAsync(reversal, BksPayload.Parse("{}"), "r1", TestContext.Current.CancellationToken);
        var asReverse = await session.ReverseAsync(scenario.Code, original, BksPayload.Parse("""{"account":"001","amount":1}"""), "r2", TestContext.Current.CancellationToken);

        Assert.Equal(BksErrorCodes.ModeMismatchTag, asExecute.Errors[0].Tag);
        Assert.Equal(BksErrorCodes.ModeMismatchTag, asReverse.Errors[0].Tag);
        Assert.Equal(110, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task EstornoRecusadoPorNegocioNaoConta()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var original = (await scenario.DepositAsync("10", "k1")).Value!.AuthorizationCode!.Value;
        var refused = await ReverseAsync(scenario, original, "r1", """{"reason":"no"}""");
        var accepted = await ReverseAsync(scenario, original, "r2");

        Assert.Equal("REVERSAL.REFUSED", refused.Errors[0].Tag);
        Assert.True(accepted.IsSuccess);
        Assert.Equal(100, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task OEstornoDeclaraOCodigoNumericoDaOriginal()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var reversal = await ReversalCodeAsync(scenario);

        Assert.Equal(scenario.Code, await fixture.ReadAsync<int>("SELECT reverses FROM bks.transactionCatalog WHERE code = @reversal", new { reversal }));
    }

    private async Task<BksResult<BksReply>> ReverseAsync(Scenario scenario, long original, string key, string json = "{}")
    {
        var code = await ReversalCodeAsync(scenario);
        await using var session = await scenario.OpenAsync();
        return await session.ReverseAsync(code, original, BksPayload.Parse(json), key, TestContext.Current.CancellationToken);
    }

    private async Task<int> ReversalCodeAsync(Scenario scenario)
    {
        var code = scenario.Code + Scenario.Reverse;
        await fixture.RunAsync(
            "CALL bks.spxCatalogRegister(@code, 'WALLET.DEPOSIT.REVERSE', 1, 'SinglePhase', 'wallet.sptDepositReverse', bks.fcnLayout('reason text(20) optional'), bks.fcnLayout('balance decimal, reverses integer'), pReverses => @original)",
            new { code, original = scenario.Code });
        return code;
    }
}
