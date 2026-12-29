using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Xunit;

namespace Bks.Engine.Tests;

public sealed class ContractTests(EngineFixture fixture)
{
    [Fact]
    public async Task ProcedureAntigaRodaPeloContratoDoCliente()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, _) => engine.Contract<OldContract>());
        await scenario.UseCodeAsync("wallet.old_deposit", OldContract.ContractName, requiresCode: false);
        var first = await scenario.DepositAsync("10.5", "k1");

        Assert.Equal("""{"balance":110.5}""", first.Value!.Output.Json);
        Assert.True((await scenario.DepositAsync("10.5", "k1")).Value!.IsReplay);
        Assert.Equal(110.5m, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task RecusaDoContratoDesfazEFicaNoLog()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, _) => engine.Contract<OldContract>());
        await scenario.UseCodeAsync("wallet.old_deposit", OldContract.ContractName, requiresCode: false);
        Assert.Equal("OLD.9", (await scenario.DepositAsync("5000", "k1")).Errors[0].Tag);
        Assert.Equal((100m, 1), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Fact]
    public async Task ProcedureAntigaQueFazCommitEBarradaPeloBanco()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, _) => engine.Contract<OldContract>());
        await scenario.UseCodeAsync("wallet.old_commit", OldContract.ContractName, requiresCode: false);
        Assert.Contains("2D000", (await scenario.DepositAsync("10", "k1")).Errors[0].Description, StringComparison.Ordinal);
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Fact]
    public async Task ContratoNaoRegistradoERecusado()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.UseCodeAsync("wallet.old_deposit", OldContract.ContractName, requiresCode: false);
        Assert.Equal(BksErrorCodes.NotSupportedTag, (await scenario.DepositAsync("10", "k1")).Errors[0].Tag);
    }

    [Fact]
    public async Task ContratoRepetidoFalhaAoCriarOMotor()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, _) => engine.Contract<OldContract>().Contract<OldContract>());
        Assert.Throws<InvalidOperationException>(() => scenario.Engine);
    }

    private sealed class OldContract : BksTransactionContract
    {
        public const string ContractName = "WALLET.OLD";

        public override string Name => ContractName;

        public override IReadOnlyList<BksProcedureParameter> Write(BksProcedureRequest request)
        {
            var fields = request.Payload.To<JsonObject>()!;
            return
            [
                new("p_empresa", BksParameterType.Text, request.Context.TenantId),
                new("p_conta", BksParameterType.Text, fields["account"]!.GetValue<string>()),
                new("p_valor", BksParameterType.Decimal, fields["amount"]!.GetValue<decimal>()),
                new("p_saldo", BksParameterType.Decimal),
                new("p_retorno", BksParameterType.SmallInt),
            ];
        }

        public override BksProcedureReply Read(IReadOnlyDictionary<string, object?> outputs) => outputs["p_retorno"] is (short)0
            ? BksProcedureReply.Success(BksPayload.From(new { balance = outputs["p_saldo"] }))
            : BksProcedureReply.Refused(61900, $"OLD.{outputs["p_retorno"]}", "Recusada pela procedure antiga.");
    }
}
