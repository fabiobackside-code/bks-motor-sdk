using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests;

public sealed class ReviewCorrectionTests(EngineFixture fixture)
{
    private const string Pay = """{"account":"001","amount":10}""";
    private const string WithPin = """{"account":"001","amount":10,"pin":"123456"}""";
    private const string OtherPin = """{"account":"001","amount":10,"pin":"654321"}""";
    private const int TypedCode = 999001;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DecisaoRepetidaSoEReenvioComOMesmoPinEOMesmoUsuario(bool confirm)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var (_, target) = await PrepareAsync(scenario);
        Assert.True((await DecideAsync(scenario, target, confirm, WithPin)).IsSuccess);

        var replay = await DecideAsync(scenario, target, confirm, WithPin);
        var otherPin = await DecideAsync(scenario, target, confirm, OtherPin);
        var otherUser = await DecideAsync(scenario, target, confirm, WithPin, "bia");

        Assert.True(replay.Value!.IsReplay);
        Assert.Equal(40505, Assert.Single(otherPin.Errors).Code);
        Assert.Equal(40505, Assert.Single(otherUser.Errors).Code);
        var row = await fixture.ReadAsync<string>("SELECT to_jsonb(l)::text FROM bks.transactionLog AS l WHERE l.tenantId = @Tenant", new { scenario.Tenant });
        Assert.DoesNotContain("123456", row, StringComparison.Ordinal);
        Assert.Matches("\"decisionsensitivedigest\": \"[0-9a-f]{64}\"", row);
    }

    [Theory]
    [InlineData(typeof(BksReply), false)]
    [InlineData(typeof(BksLogEntry), false)]
    [InlineData(typeof(BksPreparedEntry), false)]
    [InlineData(typeof(BksIdentity), true)]
    [InlineData(typeof(BksTenant), true)]
    public void TipoPublicoCresceSemQuebrarQuemConsome(Type type, bool hasRequiredMembers)
    {
        Assert.Empty(Assert.Single(type.GetConstructors()).GetParameters());
        Assert.Null(type.GetMethod("Deconstruct"));
        Assert.All(type.GetProperties(), static property =>
            Assert.Contains(typeof(IsExternalInit), property.SetMethod!.ReturnParameter.GetRequiredCustomModifiers()));
        Assert.Equal(hasRequiredMembers, type.GetProperties().Any(static property => property.IsDefined(typeof(RequiredMemberAttribute))));
    }

    [Fact]
    public void TiposDeRespostaSaoCriadosForaDoMotorEOLogDesserializa()
    {
        var reply = (BksReply)Activator.CreateInstance(typeof(BksReply))!;
        var prepared = (BksPreparedEntry)Activator.CreateInstance(typeof(BksPreparedEntry))!;
        var entry = (BksLogEntry)Activator.CreateInstance(typeof(BksLogEntry))!;
        var written = entry with { AuthorizationCode = 42, TransactionTag = "WALLET.DEPOSIT", CreatedAt = new DateTime(2026, 12, 29), DecidedBy = "ana" };

        var read = JsonSerializer.Deserialize<BksLogEntry>(JsonSerializer.Serialize(written));

        Assert.Equal(written, read);
        Assert.True(reply.Output.IsObject);
        Assert.Equal(0, prepared.AuthorizationCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EtapaQueEncerraATransacaoRecebeErroProprioEEvento(bool rollback)
    {
        await using var scenario = await fixture.NewScenarioAsync(rollback
            ? static (engine, code) => engine.Transaction(code, static t => t.Step<RollsBack>())
            : static (engine, code) => engine.Transaction(code, static t => t.Step<SwallowsCommit>()));
        await scenario.UseCodeAsync();
        var events = new List<string>();
        using var listener = Listen(scenario.Code, events);

        var result = await scenario.DepositAsync("10", "k1");

        var error = Assert.Single(result.Errors);
        var step = rollback ? nameof(RollsBack) : nameof(SwallowsCommit);
        Assert.Equal((40411, "STEP.TRANSACTIONENDED", BksErrorKind.System, step), (error.Code, error.Tag, error.Kind, error.Source));
        Assert.Contains(events, static item => item.StartsWith("bks.transaction.ended", StringComparison.Ordinal));
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
        Assert.Equal(7, await fixture.ReadAsync<decimal>("SELECT used FROM wallet.daily WHERE tenantId = @Tenant", new { scenario.Tenant }));
    }

    [Fact]
    public async Task EtapaQueEncerraATransacaoEDepoisLancaExcecaoRecebeErroProprio()
    {
        await using var scenario = await fixture.NewScenarioAsync(
            static (engine, code) => engine.Transaction(code, static t => t.Step<RollsBackThenThrows>()));
        await scenario.UseCodeAsync();
        var events = new List<string>();
        var statuses = new List<ActivityStatusCode>();
        using var listener = Listen(scenario.Code, events, statuses);

        var error = Assert.Single((await scenario.DepositAsync("10", "k1")).Errors);

        Assert.Equal((40411, nameof(RollsBackThenThrows)), (error.Code, error.Source));
        Assert.Contains(nameof(RollsBackThenThrows), error.StackTrace, StringComparison.Ordinal);
        Assert.Equal(ActivityStatusCode.Error, Assert.Single(statuses));
        Assert.Contains(events, static item => item.StartsWith("bks.transaction.ended", StringComparison.Ordinal));
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Theory]
    [InlineData(Drop.Throws)]
    [InlineData(Drop.Swallowed)]
    [InlineData(Drop.SwallowedThenCalls)]
    [InlineData(Drop.SwallowedThenThrows)]
    public async Task QuedaDaConexaoNaEtapaEInfraestruturaESemEventoDeTransacaoEncerrada(Drop drop)
    {
        await using var scenario = await fixture.NewScenarioAsync((engine, code) => engine.Transaction(code, t => _ = drop switch
        {
            Drop.Throws => t.Step<LosesConnection>(),
            Drop.Swallowed => t.Step<LosesConnectionAndReturns>(),
            Drop.SwallowedThenCalls => t.Step<LosesConnectionThenCalls>(),
            _ => t.Step<LosesConnectionThenThrows>(),
        }));
        await scenario.UseCodeAsync();
        var events = new List<string>();
        using var listener = Listen(scenario.Code, events);

        var error = Assert.Single((await scenario.DepositAsync("10", "k1")).Errors);

        Assert.Equal((50101, BksErrorKind.Infrastructure), (error.Code, error.Kind));
        Assert.Contains(events, static item => item.StartsWith("bks.error", StringComparison.Ordinal));
        Assert.DoesNotContain(events, static item => item.StartsWith("bks.transaction.ended", StringComparison.Ordinal));
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ProcedureChamadaDepoisDeEncerrarATransacaoNaoFica(bool restart)
    {
        await using var scenario = await fixture.NewScenarioAsync(restart
            ? static (engine, code) => engine.Transaction(code, static t => t.Step<RestartsThenCalls>())
            : static (engine, code) => engine.Transaction(code, static t => t.Step<EndsThenCalls>()));
        await scenario.UseCodeAsync();
        var events = new List<string>();
        using var listener = Listen(scenario.Code, events);

        var result = await scenario.DepositAsync("10", "k1");

        var error = Assert.Single(result.Errors);
        Assert.Equal((40411, restart ? nameof(RestartsThenCalls) : nameof(EndsThenCalls)), (error.Code, error.Source));
        Assert.Contains(events, static item => item.StartsWith("bks.transaction.ended", StringComparison.Ordinal));
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EtapaQueEncerraATransacaoNaDecisaoMantemAPreparada(bool confirm)
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) =>
            engine.Transaction(code + Scenario.Pay, static t => t.Step<RollsBackDecision>()));
        var (_, target) = await PrepareAsync(scenario, requiresCode: true);

        var result = await DecideAsync(scenario, target, confirm, Pay);

        var error = Assert.Single(result.Errors);
        Assert.Equal((40411, nameof(RollsBackDecision)), (error.Code, error.Source));
        Assert.Equal("Prepared", await fixture.ReadAsync<string>("SELECT status FROM bks.transactionLog WHERE tenantId = @Tenant", new { scenario.Tenant }));
        Assert.Equal(0, await fixture.ReadAsync<int>("SELECT count(*) FROM bks.transactionDecisionMark"));
    }

    [Theory]
    [InlineData("""{"account":"001","amount":1,"amount":2}""")]
    [InlineData("""{"account":"001","account":"001","amount":2}""")]
    public async Task ChaveRepetidaNoJsonERecusaDeEntrada(string json)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var written = await scenario.DepositAsync("1", "k1", json: json);
        var (_, target) = await PrepareAsync(scenario, "k2");
        var decided = await DecideAsync(scenario, target, confirm: true, json);

        Assert.Equal(40101, Assert.Single(written.Errors).Code);
        Assert.Equal(40101, Assert.Single(decided.Errors).Code);
    }

    [Fact]
    public async Task NomeDeCampoDesconhecidoNaoVaiParaATelemetria()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var events = new List<string>();
        using var listener = Listen(scenario.Code, events);

        var result = await scenario.DepositAsync("1", "k1", json: """{"account":"001","amount":1,"cpf12345":1}""");

        Assert.Equal("cpf12345", Assert.Single(result.Errors).Field);
        Assert.Contains(events, static item => item.StartsWith("bks.error", StringComparison.Ordinal));
        Assert.DoesNotContain(events, static item => item.Contains("cpf12345", StringComparison.Ordinal));
    }

    [Fact]
    public async Task TravaDaDecisaoUsaOTempoLimiteDaLinha()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var (_, target) = await PrepareAsync(scenario, timeoutSeconds: 1);
        await using var holder = new NpgsqlConnection(fixture.ConnectionString);
        await holder.OpenAsync(Ct);
        await using var held = await holder.BeginTransactionAsync(Ct);
        await holder.ExecuteAsync("SELECT 1 FROM bks.transactionLog WHERE authorizationCode = @code FOR UPDATE", new { code = target.AuthorizationCode });

        var watch = Stopwatch.StartNew();
        var result = await DecideAsync(scenario, target, confirm: true, Pay);

        Assert.Equal(50102, Assert.Single(result.Errors).Code);
        Assert.InRange(watch.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(15));
    }

    [Theory]
    [InlineData("SinglePhase")]
    [InlineData("Query")]
    public async Task ProcedureSemOsParametrosDeSaidaESaidaInvalida(string mode)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var name = $"wallet.sptGone{scenario.Code}";
        const string Body = "(pHeader jsonb, pPayload jsonb, {0} pOutput jsonb, {0} pError jsonb) LANGUAGE plpgsql AS $$ BEGIN END $$";
        await fixture.RunAsync($"CREATE PROCEDURE {name}{string.Format(Body, "INOUT")}");
        await scenario.RegisterAsync(2, name, mode);
        await fixture.RunAsync("CALL bks.spxCatalogActivate(@Code, 2)", new { scenario.Code });
        await fixture.RunAsync($"DROP PROCEDURE {name}; CREATE PROCEDURE {name}{string.Format(Body, "IN")}");
        await fixture.RunAsync(
            $"CREATE PROCEDURE {name}(pHeader jsonb, pPayload jsonb, pRequest jsonb, pState jsonb, pOutput jsonb, pError jsonb) LANGUAGE plpgsql AS $$ BEGIN END $$");

        await using var session = await scenario.OpenAsync();
        var payload = BksPayload.Parse(Pay);
        var result = mode == "Query" ? await session.QueryAsync(scenario.Code, payload, Ct) : await session.ExecuteAsync(scenario.Code, payload, "k1", Ct);

        var error = Assert.Single(result.Errors);
        Assert.Equal((mode == "Query" ? BksErrorCodes.OutputInvalid : BksErrorCodes.StateMissing, name), (error.Code, error.Source));
        Assert.Equal(0, await scenario.LogCountAsync());
    }

    [Fact]
    public async Task ContainerPodeSerDescartadoDeFormaSincrona()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var services = new ServiceCollection()
            .AddSingleton(new TestDatabase(fixture.ConnectionString))
            .AddBksEngine(static builder => builder.UsePostgreSql().Tenants<TestTenants>().Identity<TestIdentity>().Authorization<TestAuthorizer>())
            .BuildServiceProvider();
        var session = (await services.GetRequiredService<IBksEngine>()
            .OpenSessionAsync(new BksSessionRequest { TenantId = scenario.Tenant, UserId = "ana", Channel = "app" }, Ct)).Value!;
        await using (session)
        {
            Assert.True((await session.ExecuteAsync(scenario.Code, BksPayload.Parse(Pay), "k1", Ct)).IsSuccess);
        }

        services.Dispose();
    }

    [Fact]
    public async Task ChaveDeIdempotenciaTemAte200Caracteres()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var refused = await scenario.DepositAsync("1", new string('k', 201));
        await using var session = await scenario.OpenAsync();
        var reversal = await session.ReverseAsync(scenario.Code, 1, BksPayload.Parse("{}"), new string('k', 201), Ct);

        var error = Assert.Single(refused.Errors);
        Assert.Equal((40203, "KEY.TOOLONG", BksErrorKind.System), (error.Code, error.Tag, error.Kind));
        Assert.Equal(40203, Assert.Single(reversal.Errors).Code);
        Assert.Equal(0, await scenario.LogCountAsync());
        Assert.True((await scenario.DepositAsync("1", new string('k', 200))).IsSuccess);
    }

    [Fact]
    public async Task SaidaQueNaoConverteParaOTipoLevaONumeroDeAutorizacaoDaTransacaoGravada()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await fixture.RunAsync(
            "CALL bks.spxCatalogRegister(@TypedCode, 'WALLET.TYPED', 1, 'SinglePhase', 'wallet.sptDeposit', bks.fcnLayout('account text(20), amount decimal'), bks.fcnLayout('balance decimal'))",
            new { TypedCode });
        await using var session = await scenario.OpenAsync();

        var result = await session.ExecuteAsync(new TypedDeposit("001", 5), "k1", Ct);

        var error = Assert.Single(result.Errors);
        Assert.Equal((40412, "CATALOG.RESPONSEUNREADABLE", BksErrorKind.System, nameof(WrongShape)), (error.Code, error.Tag, error.Kind, error.Source));
        Assert.Equal(
            await fixture.ReadAsync<long>("SELECT authorizationCode FROM bks.transactionLog WHERE tenantId = @Tenant", new { scenario.Tenant }),
            error.AuthorizationCode);
        Assert.Equal((105m, 1), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DecisaoRepetidaSemCampoSensivelComparaQuemDecidiu(bool confirm)
    {
        await using var scenario = await fixture.NewScenarioAsync(withSensitiveKey: false);
        var (_, target) = await PrepareAsync(scenario, layout: "account text(20), amount decimal");
        Assert.True((await DecideAsync(scenario, target, confirm, Pay)).IsSuccess);

        var replay = await DecideAsync(scenario, target, confirm, Pay);
        var otherUser = await DecideAsync(scenario, target, confirm, Pay, "bia");

        Assert.True(replay.Value!.IsReplay);
        Assert.Equal(40505, Assert.Single(otherUser.Errors).Code);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DecisaoDeLinhaComCampoSensivelSemChaveERecusada(bool confirm)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var (_, target) = await PrepareAsync(scenario);
        var key = new KeySwitch();
        await using var services = new ServiceCollection()
            .AddSingleton(new TestDatabase(fixture.ConnectionString))
            .AddSingleton(key)
            .AddBksEngine(static builder => builder.UsePostgreSql().Tenants<SwitchableTenants>().Identity<TestIdentity>().Authorization<TestAuthorizer>())
            .BuildServiceProvider();
        key.Present = false;
        await using var session = (await services.GetRequiredService<IBksEngine>()
            .OpenSessionAsync(new BksSessionRequest { TenantId = scenario.Tenant, UserId = "ana", Channel = "app" }, Ct)).Value!;

        var result = confirm
            ? await session.ConfirmAsync(target, BksPayload.Parse(Pay), Ct)
            : await session.UndoAsync(target, BksPayload.Parse(Pay), Ct);

        Assert.Equal(40406, Assert.Single(result.Errors).Code);
        Assert.Equal("Prepared", await fixture.ReadAsync<string>("SELECT status FROM bks.transactionLog WHERE tenantId = @Tenant", new { scenario.Tenant }));
    }

    private static ActivityListener Listen(int code, List<string> events, List<ActivityStatusCode>? statuses = null)
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = static source => source.Name == BksDiagnostics.SourceName,
            Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (activity.GetTagItem("bks.transaction.code") is int found && found == code)
                {
                    lock (events)
                    {
                        statuses?.Add(activity.Status);
                        events.AddRange(activity.Events.Select(static item => $"{item.Name} {string.Join(' ', item.Tags.Select(static tag => tag.Value))}"));
                    }
                }
            },
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }

    private async Task<(int Code, BksTransactionLocator Target)> PrepareAsync(Scenario scenario, string key = "k1", int timeoutSeconds = 30, bool requiresCode = false, string layout = Scenario.InputLayout)
    {
        var code = scenario.Code + Scenario.Pay;
        await fixture.RunAsync(
            "CALL bks.spxCatalogRegister(@code, 'CARD.PAYMENT', 1, 'TwoPhase', 'wallet.sptReserve', bks.fcnLayout(@layout), bks.fcnLayout('balance decimal, blocked decimal, phase text'), pTimeoutSeconds => @timeoutSeconds, pRequiresCode => @requiresCode)",
            new { code, layout, timeoutSeconds, requiresCode });
        await using var session = await scenario.OpenAsync();
        var prepared = await session.PrepareAsync(code, BksPayload.Parse(Pay), key, Ct);
        return (code, BksTransactionLocator.ByCode(prepared.Value!.AuthorizationCode!.Value));
    }

    private static async Task<BksResult<BksReply>> DecideAsync(Scenario scenario, BksTransactionLocator target, bool confirm, string json, string user = "ana")
    {
        await using var session = await scenario.OpenAsync(user);
        var payload = BksPayload.Parse(json);
        return confirm ? await session.ConfirmAsync(target, payload, Ct) : await session.UndoAsync(target, payload, Ct);
    }

    private static Task WriteOutsideAsync(BksProcessingContext context, CancellationToken ct) => context.Connection.ExecuteAsync(
        new CommandDefinition("INSERT INTO wallet.daily VALUES (@TenantId, 7)", new { context.Call.TenantId }, cancellationToken: ct));

    private sealed class SwallowsCommit : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            var output = await context.CallProcedureAsync(ct);
            try
            {
                await context.Connection.ExecuteAsync(new CommandDefinition("COMMIT", cancellationToken: ct));
            }
            catch (PostgresException)
            {
            }

            await WriteOutsideAsync(context, ct);
            return output;
        }
    }

    private sealed class RollsBack : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            var output = await context.CallProcedureAsync(ct);
            await context.Connection.ExecuteAsync(new CommandDefinition("ROLLBACK", cancellationToken: ct));
            await WriteOutsideAsync(context, ct);
            return output;
        }
    }

    private sealed class RollsBackThenThrows : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            await context.CallProcedureAsync(ct);
            await context.Connection.ExecuteAsync(new CommandDefinition("ROLLBACK", cancellationToken: ct));
            await WriteOutsideAsync(context, ct);
            throw new FormatException("defeito da aplicação");
        }
    }

    private sealed class EndsThenCalls : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            await context.Connection.ExecuteAsync(new CommandDefinition("ROLLBACK", cancellationToken: ct));
            return await context.CallProcedureAsync(ct);
        }
    }

    private sealed class RestartsThenCalls : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            await context.Connection.ExecuteAsync(new CommandDefinition("ROLLBACK", cancellationToken: ct));
            await context.Connection.ExecuteAsync(new CommandDefinition("BEGIN TRANSACTION", cancellationToken: ct));
            return await context.CallProcedureAsync(ct);
        }
    }

    private sealed class RollsBackDecision : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            var output = await context.CallProcedureAsync(ct);
            if (context.Call.Phase != BksPhase.Prepare)
            {
                await context.Connection.ExecuteAsync(new CommandDefinition("ROLLBACK", cancellationToken: ct));
            }

            return output;
        }
    }

    public enum Drop
    {
        Throws,
        Swallowed,
        SwallowedThenCalls,
        SwallowedThenThrows,
    }

    private static Task TerminateAsync(BksProcessingContext context, CancellationToken ct) => context.Connection.ExecuteAsync(
        new CommandDefinition("SELECT pg_terminate_backend(pg_backend_pid())", cancellationToken: ct));

    private static async Task TerminateQuietlyAsync(BksProcessingContext context, CancellationToken ct)
    {
        try
        {
            await TerminateAsync(context, ct);
        }
        catch (NpgsqlException)
        {
        }
    }

    private sealed class LosesConnection : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            var output = await context.CallProcedureAsync(ct);
            await TerminateAsync(context, ct);
            return output;
        }
    }

    private sealed class LosesConnectionAndReturns : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            var output = await context.CallProcedureAsync(ct);
            await TerminateQuietlyAsync(context, ct);
            return output;
        }
    }

    private sealed class LosesConnectionThenCalls : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            await TerminateQuietlyAsync(context, ct);
            return await context.CallProcedureAsync(ct);
        }
    }

    private sealed class LosesConnectionThenThrows : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            await TerminateQuietlyAsync(context, ct);
            throw new FormatException("defeito da aplicação");
        }
    }

    private sealed class KeySwitch
    {
        public bool Present { get; set; } = true;
    }

    private sealed class SwitchableTenants(TestDatabase database, KeySwitch key) : IBksTenantDirectory
    {
        public Task<BksResult<BksTenant>> ResolveAsync(string tenantId, CancellationToken ct) => Task.FromResult(
            BksResult<BksTenant>.Success(new()
            {
                TenantId = tenantId,
                ConnectionString = new BksSecret(database.ConnectionString),
                SensitiveKey = key.Present ? new BksSecret($"hmac-{tenantId}") : null,
            }));
    }

    [BksCode(TypedCode)]
    private sealed record TypedDeposit(string Account, decimal Amount) : BksTransaction<WrongShape>;

    private sealed record WrongShape(DateTime Balance);
}
