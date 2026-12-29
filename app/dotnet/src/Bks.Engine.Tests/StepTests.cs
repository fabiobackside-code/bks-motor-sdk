using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bks.Engine.Tests;

public sealed class StepTests(EngineFixture fixture)
{
    private const string NoteLayout = Scenario.InputLayout + ", note text(40)";

    [Fact]
    public async Task PreCompletaAEntradaEOReenvioComparaAOriginal()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<AddNote>()));
        await scenario.UseCodeAsync(input: NoteLayout);
        var first = await scenario.DepositAsync("10", "k1");
        var second = await scenario.DepositAsync("10", "k1");

        Assert.True(first.IsSuccess);
        Assert.True(second.Value!.IsReplay);
        await using var session = await scenario.OpenAsync();
        var log = (await session.FindTransactionAsync(BksTransactionLocator.ByCode(first.Value!.AuthorizationCode!.Value), TestContext.Current.CancellationToken)).Value!;
        Assert.DoesNotContain("note", log.Input, StringComparison.Ordinal);
        Assert.Contains("note", log.CompletedInput!, StringComparison.Ordinal);
    }

    [Fact]
    public async Task LayoutRecusaCampoEstranhoAntesDoPre()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<AddNote>()));
        await scenario.UseCodeAsync(input: NoteLayout);
        var result = await scenario.DepositAsync("0", "k1", json: """{"account":"001","amount":1,"extra":1}""");
        Assert.Equal(("extra", BksErrorCodes.InputUnknownFieldTag), (result.Errors.Single().Field, result.Errors.Single().Tag));
        Assert.Equal(0, scenario.Probe.Calls);
    }

    [Fact]
    public async Task ValidacaoRecusaSemLogEComOsErrosDela()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<EvenOnly>()));
        await scenario.UseCodeAsync();
        var refused = await scenario.DepositAsync("3", "k1");

        Assert.Equal(("AMOUNT.ODD", "EvenOnly"), (Assert.Single(refused.Errors).Tag, refused.Errors[0].Source));
        Assert.Equal(0, await scenario.LogCountAsync());
        Assert.True((await scenario.DepositAsync("4", "k1")).IsSuccess);
        Assert.Equal(104, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task ProcessamentoEmCodigoGravaNaMesmaTransacaoSemProcedure()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<CodeDeposit>()));
        await scenario.UseCodeAsync(procedure: null);
        var result = await scenario.DepositAsync("25", "k1");

        Assert.Equal("""{"balance":125}""", result.Value!.Output.Json);
        Assert.True((await scenario.DepositAsync("25", "k1")).Value!.IsReplay);
        Assert.Equal((125m, 1), (await scenario.BalanceAsync(), scenario.Probe.Calls));
    }

    [Fact]
    public async Task RecusaDoCodigoDesfazOEfeitoEGuardaTodosOsErros()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<CodeDeposit>()));
        await scenario.UseCodeAsync(procedure: null);
        var first = await scenario.DepositAsync("5000", "k1");
        var second = await scenario.DepositAsync("5000", "k1");

        Assert.Equal(["LIMIT.DAY", "LIMIT.MONTH"], first.Errors.Select(static error => error.Tag));
        Assert.Equal(first.Errors, second.Errors);
        Assert.Equal((100m, 1, 1), (await scenario.BalanceAsync(), await scenario.LogCountAsync(), scenario.Probe.Calls));
    }

    [Theory]
    [InlineData("71", BksErrorKind.Infrastructure)]
    [InlineData("72", BksErrorKind.System)]
    [InlineData("73", BksErrorKind.System)]
    [InlineData("74", BksErrorKind.System)]
    public async Task FalhaTecnicaDoCodigoDesfazTudoELiberaAChave(string amount, BksErrorKind kind)
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<CodeDeposit>()));
        await scenario.UseCodeAsync(procedure: null);
        if (amount == "73")
        {
            await Assert.ThrowsAsync<FormatException>(() => scenario.DepositAsync(amount, "k1"));
        }
        else
        {
            Assert.Equal(kind, (await scenario.DepositAsync(amount, "k1")).Errors[0].Kind);
        }

        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
        Assert.True((await scenario.DepositAsync("1", "k1")).IsSuccess);
    }

    [Fact]
    public async Task CodigoPodeChamarAProcedureDoCatalogo()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<AroundProcedure>()));
        await scenario.UseCodeAsync();
        Assert.True((await scenario.DepositAsync("10", "k1")).IsSuccess);
        Assert.Equal("ACCOUNT.NOTFOUND", (await scenario.DepositAsync("0", "k2", json: """{"account":"999","amount":1}""")).Errors[0].Tag);
        Assert.Equal((110m, 2), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Fact]
    public async Task PosRodaUmaVezDepoisDoCommitESoNoSucesso()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<AfterCommit>()));
        await scenario.UseCodeAsync();
        Assert.False((await scenario.DepositAsync("10", "k1")).Value!.PostProcessingFailed);
        await scenario.DepositAsync("10", "k1");
        await scenario.DepositAsync("5000", "k2");
        Assert.Equal(1, scenario.Probe.Calls);
    }

    [Fact]
    public async Task PosQueFalhaNaoDesfazEAvisa()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<BrokenAfter>()));
        await scenario.UseCodeAsync();
        var result = await scenario.DepositAsync("10", "k1");
        Assert.True(result.IsSuccess);
        Assert.True(result.Value!.PostProcessingFailed);
        Assert.Equal(110, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task AplicacaoSemAEtapaRecusaEmVezDeRodarIncompleta()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.UseCodeAsync();
        Assert.Equal(BksErrorCodes.NotSupportedTag, (await scenario.DepositAsync("10", "k1")).Errors[0].Tag);
        Assert.Equal(100, await scenario.BalanceAsync());
    }

    [Fact]
    public async Task EtapaSemAMarcaNoCatalogoERecusada()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<EvenOnly>()));
        Assert.Contains("requiresCode", (await scenario.DepositAsync("10", "k1")).Errors[0].Description, StringComparison.Ordinal);
    }

    [Fact]
    public void RegistroRepetidoFalhaNaSubida()
    {
        static void Add(Action<BksEngineBuilder> configure) => new ServiceCollection().AddBksEngine(configure);
        Assert.Throws<InvalidOperationException>(() => Add(static engine => engine.Transaction(1, static t => t.Step<EvenOnly>().Step<EvenOnly>())));
        Assert.Throws<InvalidOperationException>(() => Add(static engine => engine.Transaction(1, static t => t.Step<EvenOnly>()).Transaction(1, static t => t.Step<EvenOnly>())));
        Assert.Throws<InvalidOperationException>(() => Add(static engine => engine.Transaction(1, static _ => { })));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void CodigoZeroOuNegativoRecusaNaSubida(int code) => Assert.Throws<ArgumentOutOfRangeException>(
        () => new ServiceCollection().AddBksEngine(engine => engine.Transaction(code, static t => t.Step<EvenOnly>())));

    private static decimal Amount(BksPayload payload) => payload.To<JsonObject>()!["amount"]!.GetValue<decimal>();

    private sealed class AddNote(StepProbe probe) : BksPreProcessingStep
    {
        public override Task<BksResult<BksPayload>> RunAsync(BksStepContext context, CancellationToken ct)
        {
            probe.Hit();
            var fields = context.Payload.To<JsonObject>()!;
            fields["note"] = Guid.NewGuid().ToString();
            return Task.FromResult(BksResult<BksPayload>.Success(BksPayload.From(fields)));
        }
    }

    private sealed class EvenOnly : BksValidationStep
    {
        public override Task<IReadOnlyList<BksError>> RunAsync(BksStepContext context, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<BksError>>(
                Amount(context.Payload) % 2 == 0 ? [] : [BksError.Business(61010, "AMOUNT.ODD", "Só valor par.", "amount")]);
    }

    private sealed class CodeDeposit(StepProbe probe) : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            probe.Hit();
            var amount = Amount(context.Call.Payload);
            var balance = await context.Connection.ExecuteScalarAsync<decimal>(new CommandDefinition(
                "UPDATE wallet.account SET balance = balance + @amount WHERE tenantId = @TenantId AND number = '001' RETURNING balance",
                new { amount, context.Call.TenantId }, cancellationToken: ct));
            switch (amount)
            {
                case 71:
                    return BksResult<BksPayload>.Failure(new BksError(59001, "ACQUIRER.DOWN", BksErrorKind.Infrastructure, "Fora do ar."));
                case 72:
                    await context.Connection.ExecuteAsync("COMMIT");
                    break;
                case 73:
                    throw new FormatException("defeito da aplicação");
                case 74:
                    try
                    {
                        await context.Connection.ExecuteAsync("COMMIT");
                    }
                    catch (Npgsql.PostgresException)
                    {
                    }

                    break;
                case > 1000:
                    return BksResult<BksPayload>.Failure(
                        BksError.Business(61011, "LIMIT.DAY", "Limite do dia."), BksError.Business(61012, "LIMIT.MONTH", "Limite do mês.", "amount"));
            }

            return BksResult<BksPayload>.Success(BksPayload.From(new { balance }));
        }
    }

    private sealed class AroundProcedure : BksProcessingStep
    {
        public override Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct) => context.CallProcedureAsync(ct);
    }

    private sealed class AfterCommit(StepProbe probe, TestDatabase database) : BksPostProcessingStep
    {
        public override async Task RunAsync(BksPostProcessingContext context, CancellationToken ct)
        {
            await using var other = new Npgsql.NpgsqlConnection(database.ConnectionString);
            var status = await other.ExecuteScalarAsync<string>(
                "SELECT status FROM bks.transactionLog WHERE authorizationCode = @AuthorizationCode", new { context.Reply.AuthorizationCode });
            Assert.Equal("Succeeded", status);
            probe.Hit();
        }
    }

    private sealed class BrokenAfter : BksPostProcessingStep
    {
        public override Task RunAsync(BksPostProcessingContext context, CancellationToken ct) => throw new TimeoutException("fila fora");
    }
}
