using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bks.Engine.Tests;

public sealed class ErrorModelTests(EngineFixture fixture)
{
    [Fact]
    public async Task ErroDeLayoutTemCodigoTagTipoCampoEOrigemDoMotor()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var error = Assert.Single((await scenario.DepositAsync("\"dez\"", "k1")).Errors);

        Assert.Equal((BksErrorCodes.InputWrongType, BksErrorCodes.InputWrongTypeTag, BksErrorKind.System), (error.Code, error.Tag, error.Kind));
        Assert.Equal(("amount", BksError.EngineSource), (error.Field, error.Source));
        Assert.Null(error.StackTrace);
    }

    [Fact]
    public async Task ChaveAusenteEAcessoNegadoSaoSistema()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var noKey = Assert.Single((await scenario.DepositAsync("10", " ")).Errors);
        var denied = Assert.Single((await scenario.DepositAsync("10", "k1", "semacesso")).Errors);

        Assert.Equal((40201, BksErrorKind.System), (noKey.Code, noKey.Kind));
        Assert.Equal((40302, BksErrorKind.System), (denied.Code, denied.Kind));
    }

    [Fact]
    public async Task RecusaDaProcedureENegocioComOrigemNoLog()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var error = Assert.Single((await scenario.DepositAsync("5000", "k1")).Errors);

        Assert.Equal((61002, "AMOUNT.LIMIT", BksErrorKind.Business, "wallet.sptDeposit"), (error.Code, error.Tag, error.Kind, error.Source));
        var logged = await fixture.ReadAsync<string>(
            "SELECT error::text FROM bks.transactionLog WHERE tenantId = @Tenant AND status = 'Refused'", new { scenario.Tenant });
        Assert.Contains("\"code\": 61002", logged, StringComparison.Ordinal);
        Assert.Contains("\"source\": \"wallet.sptDeposit\"", logged, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("16")]
    [InlineData("17")]
    [InlineData("18")]
    public async Task RecusaForaDoContratoESistemaENaoDeixaLog(string amount)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var error = Assert.Single((await scenario.DepositAsync(amount, "k1")).Errors);

        Assert.Equal((BksErrorCodes.RefusalInvalid, BksErrorKind.System), (error.Code, error.Kind));
        Assert.StartsWith("wallet.sptDeposit", error.Source, StringComparison.Ordinal);
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
        Assert.True((await scenario.DepositAsync("1", "k1")).IsSuccess);
    }

    [Theory]
    [InlineData("SinglePhase")]
    [InlineData("Query")]
    public async Task SaidaDaProcedureQueNaoEObjetoEErroDeSistemaENaoDeixaLog(string mode)
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.RegisterAsync(2, "wallet.sptList", mode);
        await fixture.RunAsync("CALL bks.spxCatalogActivate(@Code, 2)", new { scenario.Code });
        await using var session = await scenario.OpenAsync();
        var payload = BksPayload.Parse("""{"account":"001","amount":1}""");
        var ct = TestContext.Current.CancellationToken;
        var result = mode == "Query" ? await session.QueryAsync(scenario.Code, payload, ct) : await session.ExecuteAsync(scenario.Code, payload, "k1", ct);

        var error = Assert.Single(result.Errors);
        Assert.Equal((40410, "CATALOG.OUTPUTINVALID", BksErrorKind.System, "wallet.sptList"), (error.Code, error.Tag, error.Kind, error.Source));
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    [Fact]
    public async Task SaidaDaEtapaEmCodigoQueNaoEObjetoLevaONomeDaEtapa()
    {
        await using var scenario = await fixture.NewScenarioAsync(static (engine, code) => engine.Transaction(code, static t => t.Step<ArrayOutput>()));
        await scenario.UseCodeAsync();
        var error = Assert.Single((await scenario.DepositAsync("10", "k1")).Errors);

        Assert.Equal((BksErrorCodes.OutputInvalid, nameof(ArrayOutput)), (error.Code, error.Source));
        Assert.Equal((100m, 0), (await scenario.BalanceAsync(), await scenario.LogCountAsync()));
    }

    private sealed class ArrayOutput : BksProcessingStep
    {
        public override async Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct)
        {
            await context.CallProcedureAsync(ct);
            return BksResult<BksPayload>.Success(BksPayload.Parse("[1]"));
        }
    }

    [Fact]
    public async Task ErroDeDadoNaProcedureEFalhaDaProcedureComSqlstate()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var error = Assert.Single((await scenario.DepositAsync("19", "k1")).Errors);

        Assert.Equal((BksErrorCodes.ProcedureFailure, BksErrorKind.System), (error.Code, error.Kind));
        Assert.Contains("wallet.sptDeposit: SQLSTATE 22012", error.Source, StringComparison.Ordinal);
        Assert.NotNull(error.StackTrace);
        Assert.Equal(0, await scenario.LogCountAsync());
    }

    [Fact]
    public async Task TempoEsgotadoEInfraestrutura()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        await scenario.RegisterAsync(2, "wallet.sptDeposit", timeoutSeconds: 1);
        await fixture.RunAsync("CALL bks.spxCatalogActivate(@Code, 2)", new { scenario.Code });
        var holder = fixture.RunAsync("SELECT 1 FROM wallet.account WHERE tenantId = @Tenant FOR UPDATE; SELECT pg_sleep(3)", new { scenario.Tenant });
        await Task.Delay(500, TestContext.Current.CancellationToken);
        var error = Assert.Single((await scenario.DepositAsync("20", "k1")).Errors);
        await holder;

        Assert.Equal((50102, BksErrorKind.Infrastructure), (error.Code, error.Kind));
        Assert.Equal(0, await scenario.LogCountAsync());
    }

    [Fact]
    public async Task BancoForaDoArNaAberturaEInfraestrutura()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var engine = new ServiceCollection()
            .AddSingleton(new TestDatabase("Host=127.0.0.1;Port=1;Database=nada;Username=x;Password=x;Timeout=2"))
            .AddBksEngine(builder => builder.UsePostgreSql().Tenants<TestTenants>().Identity<TestIdentity>().Authorization<TestAuthorizer>())
            .BuildServiceProvider();
        await using (engine)
        {
            var session = (await engine.GetRequiredService<IBksEngine>()
                .OpenSessionAsync(new BksSessionRequest { TenantId = scenario.Tenant, UserId = "ana", Channel = "app" }, TestContext.Current.CancellationToken)).Value!;
            await using (session)
            {
                var error = Assert.Single((await session.ExecuteAsync(
                    scenario.Code, BksPayload.Parse("""{"account":"001","amount":1}"""), "k1", TestContext.Current.CancellationToken)).Errors);
                Assert.Equal(BksErrorKind.Infrastructure, error.Kind);
                Assert.Contains(error.Code, new[] { BksErrorCodes.DatabaseFailure, BksErrorCodes.DatabaseTimeout });
            }
        }
    }

    [Fact]
    public async Task EventoDoSpanLevaCodigoETag()
    {
        await using var scenario = await fixture.NewScenarioAsync();
        var events = new List<ActivityEvent>();
        var statuses = new List<ActivityStatusCode>();
        using var listener = new ActivityListener
        {
            ShouldListenTo = static source => source.Name == BksDiagnostics.SourceName,
            Sample = static (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (activity.GetTagItem("bks.transaction.code") is int code && code == scenario.Code)
                {
                    lock (events)
                    {
                        events.AddRange(activity.Events);
                        statuses.Add(activity.Status);
                    }
                }
            },
        };
        ActivitySource.AddActivityListener(listener);

        await scenario.DepositAsync("5000", "k1");

        var error = Assert.Single(events, static item => item.Name == "bks.error");
        Assert.Equal(61002, error.Tags.Single(static tag => tag.Key == "bks.error.code").Value);
        Assert.Equal("AMOUNT.LIMIT", error.Tags.Single(static tag => tag.Key == "bks.error.tag").Value);
        Assert.Equal(ActivityStatusCode.Unset, Assert.Single(statuses));
    }

    [Fact]
    public void TodoCodigoDoMotorFicaNaFaixaDoTipoESemRepeticao()
    {
        foreach (var (code, (_, kind)) in BksErrorCodes.All)
        {
            Assert.Equal(kind, BksError.KindOf(code));
        }

        Assert.Equal(BksErrorCodes.All.Count, BksErrorCodes.All.Values.Select(static item => item.Tag).Distinct().Count());
    }

    [Fact]
    public void ErroDeNegocioDoConsumidorRecusaCodigoForaDaFaixa()
    {
        Assert.Throws<ArgumentOutOfRangeException>(static () => BksError.Business(60500, "X.Y", "Faixa do motor."));
        Assert.Equal(BksErrorKind.Business, BksError.Business(61000, "X.Y", "Na faixa.").Kind);
    }
}
