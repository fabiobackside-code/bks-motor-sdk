using System;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Bks.Engine.Tests;

public sealed class SinglePhaseTests(EngineFixture fixture)
{
    [Fact]
    public async Task DepositoGravaEfeitoELog()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var result = await scenario.DepositAsync("50.25", "k1");

        Assert.True(result.IsSuccess);
        Assert.Equal("""{"balance": 150.25}""", result.Value!.Output.Json);
        Assert.False(result.Value.IsReplay);
        Assert.Equal(
            ("Succeeded", 1),
            (await fixture.ReadAsync<string>("SELECT status FROM bks.transactionLog WHERE tenantId = @Tenant", new { scenario.Tenant }), await scenario.LogCountAsync()));
    }

    [Fact]
    public async Task ReenvioDevolveAMesmaRespostaSemRepetirOEfeito()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var first = await scenario.DepositAsync("50", "k1");
        var second = await scenario.DepositAsync("50.0", "k1");

        Assert.True(second.Value!.IsReplay);
        Assert.Equal(first.Value!.AuthorizationCode, second.Value.AuthorizationCode);
        Assert.Equal(first.Value.Output.Json, second.Value.Output.Json);
        Assert.Equal(150, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task QuarentaChamadasJuntasComAMesmaChaveDaoUmEfeito()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var results = await Task.WhenAll(Enumerable.Range(0, 40).Select(_ => scenario.DepositAsync("10", "k1")));

        Assert.All(results, static result => Assert.True(result.IsSuccess));
        Assert.Single(results, static result => !result.Value!.IsReplay);
        Assert.Single(results.Select(static result => result.Value!.Output.Json).Distinct());
        Assert.Equal(110, await scenario.BalanceAsync());
        Assert.Equal(1, await scenario.LogCountAsync());
    }

    [Theory]
    [InlineData("99", "ana")]
    [InlineData("10", "bia")]
    public async Task MesmaChaveComOutroPedidoOuOutroUsuarioERecusada(string amount, string user)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.DepositAsync("10", "k1");
        var result = await scenario.DepositAsync(amount, "k1", user);

        Assert.Equal(BksErrorCodes.KeyConflictTag, Assert.Single(result.Errors).Tag);
        Assert.Equal(110, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task RecusaDeNegocioDesfazAProcedureMasFicaNoLogENoReenvio()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var first = await scenario.DepositAsync("5000", "k1");
        var second = await scenario.DepositAsync("5000", "k1");

        Assert.Equal(first.Errors, second.Errors);
        Assert.Equal((BksErrorKind.Business, "AMOUNT.LIMIT"), (first.Errors[0].Kind, first.Errors[0].Tag));
        Assert.Equal(100, await scenario.BalanceAsync());
        Assert.Equal(1, await scenario.LogCountAsync());
    }

    [Theory]
    [InlineData("13", BksErrorCodes.ProcedureFailureTag, BksErrorKind.System)]
    [InlineData("14", BksErrorCodes.OutcomeUnknownTag, BksErrorKind.Infrastructure)]
    public async Task FalhaTecnicaDesfazTudoELiberaAChave(string amount, string tag, BksErrorKind kind)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var failed = await scenario.DepositAsync(amount, "k1");

        var error = Assert.Single(failed.Errors);
        Assert.Equal((tag, kind), (error.Tag, error.Kind));
        Assert.StartsWith("wallet.sptDeposit", error.Source, StringComparison.Ordinal);
        Assert.DoesNotContain("sigiloso", error.Source, StringComparison.Ordinal);
        Assert.NotNull(error.StackTrace);
        Assert.DoesNotContain("sigiloso", error.Description, StringComparison.Ordinal);
        Assert.Equal(0, await scenario.LogCountAsync());
        Assert.True((await scenario.DepositAsync("20", "k1")).IsSuccess);
        Assert.Equal(120, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task TempoEsgotadoDesfazTudo()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.RegisterAsync(2, "wallet.sptDeposit", timeoutSeconds: 1);
        await fixture.RunAsync("CALL bks.spxCatalogActivate(@Code, 2)", new { scenario.Code });
        var holder = fixture.RunAsync("SELECT 1 FROM wallet.account WHERE tenantId = @Tenant FOR UPDATE; SELECT pg_sleep(3)", new { scenario.Tenant });
        await Task.Delay(500, TestContext.Current.CancellationToken);
        var result = await scenario.DepositAsync("20", "k1");
        await holder;

        Assert.Equal(BksErrorCodes.DatabaseTimeoutTag, Assert.Single(result.Errors).Tag);
        Assert.Equal(100, await scenario.BalanceAsync());
        Assert.Equal(0, await scenario.LogCountAsync());
    }

    [Fact]
    public async Task JsonErradoVoltaComUmErroPorCampoSemLogESemPrenderAChave()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var result = await scenario.DepositAsync("0", "k1", json: """{"amount":"abc","pin":"1234567","extra":1}""");

        Assert.Equal(
            [("account", BksErrorCodes.InputRequiredTag), ("amount", BksErrorCodes.InputWrongTypeTag), ("extra", BksErrorCodes.InputUnknownFieldTag), ("pin", BksErrorCodes.InputTooLongTag)],
            result.Errors.Select(static error => (error.Field, error.Tag)).Order());
        Assert.DoesNotContain(result.Errors, static error => error.Description.Contains("1234567", StringComparison.Ordinal));
        Assert.Equal(0, await scenario.LogCountAsync());
        Assert.True((await scenario.DepositAsync("20", "k1")).IsSuccess);
    }

    [Theory]
    [InlineData("não é json")]
    [InlineData("[1]")]
    [InlineData("")]
    public async Task CorpoQueNaoEObjetoERecusado(string json)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var result = await scenario.DepositAsync("0", "k1", json: json);
        Assert.Equal(BksErrorCodes.InputNotJsonTag, Assert.Single(result.Errors).Tag);
    }

    [Fact]
    public async Task CampoSensivelNaoVaiParaOLog()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.DepositAsync("0", "k1", json: """{"account":"001","amount":10,"pin":"987654"}""");
        var input = await fixture.ReadAsync<string>("SELECT input::text FROM bks.transactionLog WHERE tenantId = @Tenant", new { scenario.Tenant });
        Assert.Equal("""{"amount": 10, "account": "001"}""", input);
    }

    [Fact]
    public async Task SemChaveNaoGrava()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        Assert.Equal(BksErrorCodes.KeyRequiredTag, Assert.Single((await scenario.DepositAsync("10", " ")).Errors).Tag);
        Assert.Equal(100, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task RecordTipadoUsaAMesmaLinhaDoCatalogo()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await fixture.RunAsync(
            "CALL bks.spxCatalogRegister(900001, 'WALLET.TYPED', 1, 'SinglePhase', 'wallet.sptDeposit', bks.fcnLayout(@layout), bks.fcnLayout('balance decimal'))",
            new { layout = Scenario.InputLayout });
        await using var session = await scenario.OpenAsync();
        var result = await session.ExecuteAsync(new TransactionDeposit { Account = "001", Amount = 7 }, "k1", TestContext.Current.CancellationToken);
        Assert.Equal(107, result.Value!.Balance);
    }

    [BksCode(900001)]
    private sealed record TransactionDeposit : BksTransaction<DepositResponse>
    {
        public required string Account { get; init; }
        public required decimal Amount { get; init; }
        public string? Pin { get; init; }
    }

    private sealed record DepositResponse(decimal Balance);
}
