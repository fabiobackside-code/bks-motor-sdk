using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Xunit;

namespace Bks.Engine.Tests;

public sealed class TwoPhaseTests(EngineFixture fixture)
{
    private const string Pay = """{"account":"001","amount":10,"reason":null}""";
    private const string Paid = """{"account":"001","amount":10,"reason":"ok"}""";

    [Fact]
    public async Task PrepararBloqueiaOValorSemDebitarEDevolveONumeroDeAutorizacao()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var result = await PrepareAsync(scenario);

        Assert.True(result.IsSuccess);
        Assert.Equal(BksTransactionStatus.Prepared, result.Value!.Status);
        Assert.Equal((100m, 10m), await AccountAsync(scenario));
        Assert.Equal("Prepared", (await FindAsync(scenario, result.Value.AuthorizationCode!.Value)).Status);
    }

    [Fact]
    public async Task ConfirmarDebitaEGravaAEntradaEQuemDecidiu()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var id = await PreparedAsync(scenario);
        var result = await DecideAsync(scenario, BksTransactionLocator.ByCode(id), confirm: true, user: "bia");

        Assert.Equal(BksTransactionStatus.Succeeded, result.Value!.Status);
        Assert.Contains("\"Confirm\"", result.Value.Output.Json);
        Assert.Equal((90m, 0m), await AccountAsync(scenario));
        var log = await FindAsync(scenario, id);
        Assert.Equal(("Succeeded", "Confirm", "ana", "bia"), (log.Status, log.Decision, log.UserId, log.DecidedBy));
        Assert.Contains("\"ok\"", log.DecisionInput!);
        Assert.Contains("\"bia\"", log.DecisionContext!);
        Assert.NotNull(log.DecisionOutput);
    }

    [Fact]
    public async Task DesfazerLiberaOBloqueio()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var result = await DecideAsync(scenario, BksTransactionLocator.ByCode(await PreparedAsync(scenario)), confirm: false);

        Assert.Equal(BksTransactionStatus.Undone, result.Value!.Status);
        Assert.Equal((100m, 0m), await AccountAsync(scenario));
    }

    [Fact]
    public async Task ConfirmarPelaChaveDeIdempotencia()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var id = await PreparedAsync(scenario, key: "k7");
        var result = await DecideAsync(scenario, BksTransactionLocator.ByKey("k7"), confirm: true);

        Assert.Equal((id, BksTransactionStatus.Succeeded), (result.Value!.AuthorizationCode!.Value, result.Value.Status));
        Assert.Equal((90m, 0m), await AccountAsync(scenario));
    }

    [Fact]
    public async Task NumeroEChaveDeTransacoesDiferentesNaoAchamNada()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var first = await PreparedAsync(scenario, key: "k1");
        await PreparedAsync(scenario, key: "k2");
        var result = await DecideAsync(scenario, new BksTransactionLocator(first, "k2"), confirm: true);

        Assert.Equal(BksErrorCodes.TwoPhaseNotFoundTag, Assert.Single(result.Errors).Tag);
        Assert.Equal((100m, 20m), await AccountAsync(scenario));
    }

    [Fact]
    public async Task SegundaConfirmacaoComAMesmaEntradaDevolveAPrimeiraSemDebitarDeNovo()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var target = BksTransactionLocator.ByCode(await PreparedAsync(scenario));
        var first = await DecideAsync(scenario, target, confirm: true);
        var second = await DecideAsync(scenario, target, confirm: true);

        Assert.True(second.Value!.IsReplay);
        Assert.Equal(first.Value!.Output.Json, second.Value.Output.Json);
        Assert.Equal((90m, 0m), await AccountAsync(scenario));
    }

    [Fact]
    public async Task SegundaConfirmacaoComOutraEntradaEConflito()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var target = BksTransactionLocator.ByCode(await PreparedAsync(scenario));
        await DecideAsync(scenario, target, confirm: true);
        var second = await DecideAsync(scenario, target, confirm: true, json: """{"account":"001","amount":10,"reason":"other"}""");

        Assert.Equal((BksErrorKind.System, BksErrorCodes.TwoPhaseConflictTag), (second.Errors[0].Kind, second.Errors[0].Tag));
        Assert.Equal((90m, 0m), await AccountAsync(scenario));
    }

    [Theory]
    [InlineData("""{"account":"001","amount":1000,"reason":"ok"}""", "amount")]
    [InlineData("""{"account":"002","amount":10,"reason":"ok"}""", "account")]
    [InlineData("""{"amount":10,"reason":"ok"}""", "account")]
    public async Task DecisaoQueMudaOuTiraCampoPreenchidoNaPreparacaoERecusada(string json, string field)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var target = BksTransactionLocator.ByCode(await PreparedAsync(scenario));
        var result = await DecideAsync(scenario, target, confirm: true, json: json);

        Assert.Equal((BksErrorCodes.TwoPhaseConflictTag, field), (Assert.Single(result.Errors).Tag, result.Errors[0].Field));
        Assert.Equal(("Prepared", (100m, 10m)), ((await FindAsync(scenario, target.AuthorizationCode!.Value)).Status, await AccountAsync(scenario)));
    }

    [Fact]
    public async Task OMesmoValorEmOutraGrafiaNaoMudaOCampo()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var target = BksTransactionLocator.ByCode(await PreparedAsync(scenario));
        var result = await DecideAsync(scenario, target, confirm: true, json: """{"account":"001","amount":10.0,"reason":"ok"}""");

        Assert.True(result.IsSuccess);
        Assert.Equal((90m, 0m), await AccountAsync(scenario));
    }

    [Theory]
    [InlineData(true, false, BksErrorCodes.TwoPhaseAlreadyConfirmedTag)]
    [InlineData(false, true, BksErrorCodes.TwoPhaseAlreadyUndoneTag)]
    public async Task DecisaoContrariaAJaTomadaERecusada(bool first, bool second, string code)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var target = BksTransactionLocator.ByCode(await PreparedAsync(scenario));
        await DecideAsync(scenario, target, first);
        var result = await DecideAsync(scenario, target, second);

        Assert.Equal((BksErrorKind.System, code), (result.Errors[0].Kind, result.Errors[0].Tag));
    }

    [Fact]
    public async Task DezesseisDecisoesJuntasDaoUmDesfechoSo()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var id = await PreparedAsync(scenario);
        var results = await Task.WhenAll(Enumerable.Range(0, 16).Select(index =>
            DecideAsync(scenario, BksTransactionLocator.ByCode(id), confirm: index % 2 == 0)));

        Assert.Single(results, static result => result.IsSuccess && !result.Value!.IsReplay);
        var log = await FindAsync(scenario, id);
        var expected = log.Status == "Succeeded" ? (90m, 0m) : (100m, 0m);
        Assert.Equal(expected, await AccountAsync(scenario));
        Assert.All(results.Where(static result => result.IsSuccess), result =>
            Assert.Equal(log.Status == "Succeeded" ? BksTransactionStatus.Succeeded : BksTransactionStatus.Undone, result.Value!.Status));
    }

    [Fact]
    public async Task DecidirSemAutorizacaoERecusadoEAPreparadaFica()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var id = await PreparedAsync(scenario);
        var result = await DecideAsync(scenario, BksTransactionLocator.ByCode(id), confirm: true, user: "semacesso");

        Assert.Equal(BksErrorCodes.AccessDeniedTag, Assert.Single(result.Errors).Tag);
        Assert.Equal("Prepared", (await FindAsync(scenario, id)).Status);
    }

    [Fact]
    public async Task OutroTenantNaoAchaAPreparada()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await using var other = await fixture.NewScenarioAsync();
        var id = await PreparedAsync(scenario);
        var result = await DecideAsync(other, BksTransactionLocator.ByCode(id), confirm: true);

        Assert.Equal(BksErrorCodes.TwoPhaseNotFoundTag, Assert.Single(result.Errors).Tag);
        Assert.Equal((100m, 10m), await AccountAsync(scenario));
    }

    [Fact]
    public async Task DecidirAFaseUnicaERecusado()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var id = (await scenario.DepositAsync("10", "k1")).Value!.AuthorizationCode!.Value;
        var result = await DecideAsync(scenario, BksTransactionLocator.ByCode(id), confirm: false);

        Assert.Equal(BksErrorCodes.TwoPhaseNotPreparedTag, Assert.Single(result.Errors).Tag);
        Assert.Equal(110, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task RecusaNaConfirmacaoMantemAPreparada()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        const string Refused = """{"account":"001","amount":77,"reason":null}""";
        var target = BksTransactionLocator.ByCode(await PreparedAsync(scenario, Refused));
        var refused = await DecideAsync(scenario, target, confirm: true, json: Refused);

        Assert.Equal((BksErrorKind.Business, "CONFIRM.REFUSED"), (refused.Errors[0].Kind, refused.Errors[0].Tag));
        Assert.Equal("Prepared", (await FindAsync(scenario, target.AuthorizationCode!.Value)).Status);
        Assert.True((await DecideAsync(scenario, target, confirm: false, json: Refused)).IsSuccess);
        Assert.Equal((100m, 0m), await AccountAsync(scenario));
    }

    [Fact]
    public async Task ReenvioDaPreparacaoConfirmadaDevolveAPrimeiraRespostaComOEstadoAtual()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var first = await PrepareAsync(scenario);
        await DecideAsync(scenario, BksTransactionLocator.ByCode(first.Value!.AuthorizationCode!.Value), confirm: true);
        var again = await PrepareAsync(scenario);

        Assert.True(again.Value!.IsReplay);
        Assert.Equal((first.Value.AuthorizationCode, BksTransactionStatus.Succeeded), (again.Value.AuthorizationCode, again.Value.Status));
        Assert.Equal(first.Value.Output.Json, again.Value.Output.Json);
        Assert.Equal((90m, 0m), await AccountAsync(scenario));
    }

    [Fact]
    public async Task ListaSoAsPreparadasAbertasDoTenantDaMaisAntigaParaAMaisNova()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await using var other = await fixture.NewScenarioAsync();
        var first = await PreparedAsync(scenario, key: "k1");
        var decided = await PreparedAsync(scenario, key: "k2");
        var last = await PreparedAsync(scenario, key: "k3");
        await PreparedAsync(other, key: "k1");
        await DecideAsync(scenario, BksTransactionLocator.ByCode(decided), confirm: false);

        await using var session = await scenario.OpenAsync("worker");
        var open = (await session.ListPreparedAsync(10, TestContext.Current.CancellationToken)).Value!;

        Assert.Equal([first, last], open.Select(static entry => entry.AuthorizationCode));
        Assert.Equal(["k1", "k3"], open.Select(static entry => entry.IdempotencyKey));
        Assert.All(open, entry => Assert.Equal((scenario.Code + Scenario.Pay, "CARD.PAYMENT"), (entry.TransactionCode, entry.TransactionTag)));
        await using var blocked = await scenario.OpenAsync("semacesso");
        Assert.Equal(2, (await blocked.ListPreparedAsync(10, TestContext.Current.CancellationToken)).Value!.Count);
    }

    [Fact]
    public async Task ProcessamentoEmCodigoRodaNasTresFasesEODesfazimentoDesfazOQueAPreparacaoFez()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code + Scenario.Pay, static t => t.Step<DailyLimit>()));
        var undone = await PreparedAsync(scenario, key: "k1", requiresCode: true);
        Assert.Equal(10, await DailyAsync(scenario));
        await DecideAsync(scenario, BksTransactionLocator.ByCode(undone), confirm: false);
        Assert.Equal((0m, 100m, 0m), (await DailyAsync(scenario), (await AccountAsync(scenario)).Balance, (await AccountAsync(scenario)).Blocked));

        var confirmed = await PreparedAsync(scenario, key: "k2", requiresCode: true);
        await DecideAsync(scenario, BksTransactionLocator.ByCode(confirmed), confirm: true);
        Assert.Equal((10m, 90m), (await DailyAsync(scenario), (await AccountAsync(scenario)).Balance));
    }

    [Fact]
    public async Task ValidacaoRecusaADecisaoAntesDoBancoEOPosRodaUmaVezPorFase()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) =>
            engine.Transaction(code + Scenario.Pay, static t => t.Step<ReasonOnConfirm>().Step<AfterDecision>()));
        var target = BksTransactionLocator.ByCode(await PreparedAsync(scenario, requiresCode: true));
        Assert.Equal([BksPhase.Prepare], scenario.Probe.Seen.Select(static context => context.Phase));

        var refused = await DecideAsync(scenario, target, confirm: true, json: Pay);
        Assert.Equal("REASON.REQUIRED", Assert.Single(refused.Errors).Tag);
        Assert.Equal(("Prepared", (100m, 10m)), ((await FindAsync(scenario, target.AuthorizationCode!.Value)).Status, await AccountAsync(scenario)));

        Assert.True((await DecideAsync(scenario, target, confirm: true)).IsSuccess);
        Assert.True((await DecideAsync(scenario, target, confirm: true)).Value!.IsReplay);
        Assert.Equal([BksPhase.Prepare, BksPhase.Confirm], scenario.Probe.Seen.Select(static context => context.Phase));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task CommitDaEtapaNaDecisaoEBarradoEAPreparadaFica(bool confirm, bool swallow)
    {
        await using var scenario = await fixture.NewScenarioAsync(swallow
            ? static (engine, code) => engine.Transaction(code + Scenario.Pay, static t => t.Step<SwallowedCommit>())
            : static (engine, code) => engine.Transaction(code + Scenario.Pay, static t => t.Step<CommitOnDecision>()));
        var id = await PreparedAsync(scenario, requiresCode: true);
        var result = await DecideAsync(scenario, BksTransactionLocator.ByCode(id), confirm);

        var error = Assert.Single(result.Errors);
        Assert.Equal((BksErrorCodes.DatabaseErrorTag, BksErrorKind.System), (error.Tag, error.Kind));
        Assert.Contains(swallow ? "encerrada" : "25000", error.Description, StringComparison.Ordinal);
        Assert.Equal(("Prepared", (100m, 10m)), ((await FindAsync(scenario, id)).Status, await AccountAsync(scenario)));
        Assert.Equal(0, await fixture.ReadAsync<int>("SELECT count(*) FROM bks.transactionDecisionMark"));
    }

    [Theory]
    [InlineData("não é json", true)]
    [InlineData("[1]", true)]
    [InlineData("", false)]
    public async Task CorpoQueNaoEObjetoNaDecisaoEErroDeEntrada(string json, bool confirm)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var id = await PreparedAsync(scenario);
        var result = await DecideAsync(scenario, BksTransactionLocator.ByCode(id), confirm, json: json);

        Assert.Equal(BksErrorCodes.InputNotJsonTag, Assert.Single(result.Errors).Tag);
        Assert.Equal(("Prepared", (100m, 10m)), ((await FindAsync(scenario, id)).Status, await AccountAsync(scenario)));
    }

    private async Task<BksResult<BksReply>> PrepareAsync(Scenario scenario, string json = Pay, string key = "k1", bool requiresCode = false)
    {
        var code = await PayCodeAsync(scenario, requiresCode);
        await using var session = await scenario.OpenAsync();
        return await session.ExecuteAsync(code, BksPayload.Parse(json), key, TestContext.Current.CancellationToken);
    }

    private async Task<long> PreparedAsync(Scenario scenario, string json = Pay, string key = "k1", bool requiresCode = false) =>
        (await PrepareAsync(scenario, json, key, requiresCode)).Value!.AuthorizationCode!.Value;

    private static async Task<BksResult<BksReply>> DecideAsync(
        Scenario scenario, BksTransactionLocator target, bool confirm, string user = "ana", string json = Paid)
    {
        await using var session = await scenario.OpenAsync(user);
        var payload = BksPayload.Parse(json);
        return confirm
            ? await session.ConfirmAsync(target, payload, TestContext.Current.CancellationToken)
            : await session.UndoAsync(target, payload, TestContext.Current.CancellationToken);
    }

    private async Task<int> PayCodeAsync(Scenario scenario, bool requiresCode)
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

    private Task<decimal> DailyAsync(Scenario scenario) =>
        fixture.ReadAsync<decimal>("SELECT coalesce((SELECT used FROM wallet.daily WHERE tenantId = @Tenant), 0)", new { scenario.Tenant });

    private static async Task<BksLogEntry> FindAsync(Scenario scenario, long id)
    {
        await using var session = await scenario.OpenAsync();
        return (await session.FindTransactionAsync(BksTransactionLocator.ByCode(id), TestContext.Current.CancellationToken)).Value!;
    }

    private static decimal Amount(BksPayload payload) => payload.To<JsonObject>()!["amount"]!.GetValue<decimal>();

    private sealed class DailyLimit : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            var delta = context.Call.Phase switch
            {
                BksPhase.Prepare => Amount(context.Call.Payload),
                BksPhase.Undo => -Amount(context.Call.Payload),
                _ => 0m,
            };
            await context.Connection.ExecuteAsync(new CommandDefinition(
                "INSERT INTO wallet.daily VALUES (@TenantId, @delta) ON CONFLICT (tenantId) DO UPDATE SET used = wallet.daily.used + @delta",
                new { context.Call.TenantId, delta }, cancellationToken: ct));
            return await context.CallProcedureAsync(ct);
        }
    }

    private sealed class CommitOnDecision : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            var output = await context.CallProcedureAsync(ct);
            if (context.Call.Phase != BksPhase.Prepare)
            {
                await context.Connection.ExecuteAsync(new CommandDefinition("COMMIT", cancellationToken: ct));
            }

            return output;
        }
    }

    private sealed class SwallowedCommit : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            var output = await context.CallProcedureAsync(ct);
            if (context.Call.Phase != BksPhase.Prepare)
            {
                try
                {
                    await context.Connection.ExecuteAsync(new CommandDefinition("COMMIT", cancellationToken: ct));
                }
                catch (Npgsql.PostgresException)
                {
                }
            }

            return output;
        }
    }

    private sealed class ReasonOnConfirm : BksValidationStep
    {
        public override Task<IReadOnlyList<BksError>> RunAsync(BksStepContext context, CancellationToken ct) => Task.FromResult<IReadOnlyList<BksError>>(
            context.Phase == BksPhase.Confirm && context.Payload.To<JsonObject>()!["reason"] is null
                ? [BksError.Business(61013, "REASON.REQUIRED", "A confirmação pede o motivo.", "reason")]
                : []);
    }

    private sealed class AfterDecision(StepProbe probe) : BksPostProcessingStep
    {
        public override Task RunAsync(BksPostProcessingContext context, CancellationToken ct)
        {
            probe.Hit(context.Call.Transaction);
            return Task.CompletedTask;
        }
    }
}
