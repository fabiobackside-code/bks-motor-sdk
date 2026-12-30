using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Bks.Engine.Tests;

public sealed class ContextTests(EngineFixture fixture)
{
    private static readonly Guid Correlation = Guid.Parse("0193f2a0-0000-7000-8000-000000000001");

    [Fact]
    public async Task ProcedureRecebeOContextoInteiroComONumeroDeAutorizacaoEOEspacoDoCliente()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, _) => engine.SourceSystem("api-caixa"));
        var reply = (await EchoAsync(scenario, "k1")).Value!;
        var header = reply.Output.To<JsonObject>()!["header"]!.AsObject();

        Assert.Equal(
            (scenario.Tenant, "ana", "sup", "app", "pos-7", "api-caixa", scenario.Code + Scenario.Echo, "WALLET.ECHO", 1, "Single", "k1"),
            (Text(header, "tenantId"), Text(header, "userId"), Text(header, "approverId"), Text(header, "channel"), Text(header, "deviceId"),
             Text(header, "sourceSystem"), header["transactionCode"]!.GetValue<int>(), Text(header, "transactionTag"), header["version"]!.GetValue<int>(), Text(header, "phase"), Text(header, "idempotencyKey")));
        Assert.Null(header["authorizationCode"]);
        Assert.Equal(reply.AuthorizationCode, reply.Output.To<JsonObject>()!["state"]!["authorizationCode"]!.GetValue<long>());
        Assert.Equal(
            ("""["Validate","Prepare","Confirm"]""", null, "Succeeded"),
            (header["actions"]!.ToJsonString(), Text(header, "fromStatus"), Text(header, "toStatus")));
        Assert.Equal(("2026-12-28", Correlation.ToString()), (Text(header, "referenceDate"), Text(header, "correlationId")));
        Assert.Equal(12, header["custom"]!["agency"]!.GetValue<int>());
        Assert.Null(header["reversesAuthorizationCode"]);
        Assert.NotNull(Text(header, "startedAt"));
    }

    [Fact]
    public async Task EtapasRecebemOMesmoContextoESoDepoisDoRegistroComONumero()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) =>
            engine.Transaction(code + Scenario.Echo, static t => t.Step<SeeBefore>().Step<SeeAfter>()));
        var reply = (await EchoAsync(scenario, "k1", requiresCode: true)).Value!;

        var (before, after) = (scenario.Probe.Seen[0], scenario.Probe.Seen[1]);
        Assert.Null(before.AuthorizationCode);
        Assert.Equal(reply.AuthorizationCode, after.AuthorizationCode);
        Assert.All(scenario.Probe.Seen, context => Assert.Equal(
            ("sup", "pos-7", Correlation, 12), (context.ApproverId, context.DeviceId, context.CorrelationId, context.Custom!.To<JsonObject>()!["agency"]!.GetValue<int>())));
    }

    [Fact]
    public async Task LogGravaOContextoFixoSemOEspacoDoCliente()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var reply = (await EchoAsync(scenario, "k1")).Value!;
        await using var session = await scenario.OpenAsync();
        var log = (await session.FindTransactionAsync(BksTransactionLocator.ByKey("k1"), TestContext.Current.CancellationToken)).Value!;
        var context = JsonNode.Parse(log.Context)!.AsObject();

        Assert.Equal(reply.AuthorizationCode, log.AuthorizationCode);
        Assert.Equal(("sup", "pos-7"), (Text(context, "approverId"), Text(context, "deviceId")));
        Assert.False(context.ContainsKey("custom"));
        Assert.DoesNotContain("agency", log.Context, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SemCorrelacaoOMotorGeraUma()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await RegisterEchoAsync(scenario, requiresCode: false);
        await using var session = await scenario.OpenAsync();
        var reply = await session.ExecuteAsync(scenario.Code + Scenario.Echo, BksPayload.Parse("{}"), "k1", TestContext.Current.CancellationToken);

        Assert.NotEqual(Guid.Empty, Guid.Parse(Text(reply.Value!.Output.To<JsonObject>()!["header"]!.AsObject(), "correlationId")!));
    }

    [Fact]
    public async Task ATagDaLinhaVaiAoContextoDaEtapaAoLogEAPreparadaSemLocalizarALinha()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code + Scenario.Echo, static t => t.Step<SeeAfter>()));
        var reply = (await EchoAsync(scenario, "k1", requiresCode: true)).Value!;
        await using var session = await scenario.OpenAsync();
        var log = (await session.FindTransactionAsync(BksTransactionLocator.ByKey("k1"), TestContext.Current.CancellationToken)).Value!;

        var seen = Assert.Single(scenario.Probe.Seen);
        Assert.Equal((scenario.Code + Scenario.Echo, "WALLET.ECHO"), (seen.TransactionCode, seen.TransactionTag));
        Assert.Equal((reply.AuthorizationCode, scenario.Code + Scenario.Echo, "WALLET.ECHO"), (log.AuthorizationCode, log.TransactionCode, log.TransactionTag));
        var context = JsonNode.Parse(log.Context)!.AsObject();
        Assert.Equal(("WALLET.ECHO", scenario.Code + Scenario.Echo), (Text(context, "transactionTag"), context["transactionCode"]!.GetValue<int>()));
    }

    [Fact]
    public async Task ASpanDoMotorLevaOCodigoEmNumeroEATag()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var tags = new System.Collections.Concurrent.ConcurrentQueue<object?>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = static source => source.Name == BksDiagnostics.SourceName,
            Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (activity.GetTagItem("bks.transaction.code") is int code && code == scenario.Code)
                {
                    tags.Enqueue(activity.GetTagItem("bks.transaction.tag"));
                }
            },
        };
        ActivitySource.AddActivityListener(listener);

        await scenario.DepositAsync("10", "k1");

        Assert.Equal(Scenario.Tag, Assert.Single(tags));
    }

    private async Task<BksResult<BksReply>> EchoAsync(Scenario scenario, string key, bool requiresCode = false)
    {
        await RegisterEchoAsync(scenario, requiresCode);
        await using var session = await scenario.OpenAsync(new BksSessionRequest
        {
            TenantId = scenario.Tenant,
            UserId = "ana",
            Channel = "app",
            ApproverId = "sup",
            DeviceId = "pos-7",
            ReferenceDate = new DateOnly(2026, 12, 28),
            CorrelationId = Correlation,
            Custom = BksPayload.Parse("""{"agency":12}"""),
        });
        return await session.ExecuteAsync(scenario.Code + Scenario.Echo, BksPayload.Parse("{}"), key, TestContext.Current.CancellationToken);
    }

    private Task RegisterEchoAsync(Scenario scenario, bool requiresCode) => fixture.RunAsync(
        "CALL bks.spxCatalogRegister(@code, 'WALLET.ECHO', 1, 'SinglePhase', 'wallet.sptEcho', bks.fcnLayout('note text(10) optional'), bks.fcnLayout('balance decimal'), pRequiresCode => @requiresCode)",
        new { code = scenario.Code + Scenario.Echo, requiresCode });

    private static string? Text(JsonObject node, string name) => node[name]?.GetValue<string>();

    private sealed class SeeBefore(StepProbe probe) : BksValidationStep
    {
        public override Task<IReadOnlyList<BksError>> RunAsync(BksStepContext context, CancellationToken ct)
        {
            probe.Hit(context.Transaction);
            return Task.FromResult<IReadOnlyList<BksError>>([]);
        }
    }

    private sealed class SeeAfter(StepProbe probe) : BksPostProcessingStep
    {
        public override Task RunAsync(BksPostProcessingContext context, CancellationToken ct)
        {
            probe.Hit(context.Call.Transaction);
            return Task.CompletedTask;
        }
    }
}
