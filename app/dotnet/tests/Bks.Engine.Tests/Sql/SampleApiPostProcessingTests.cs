using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sample.Api.Transactions;
using Bks.Engine.Sample.Api.Wallet;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Internal.Database.PostgreSql;
using Bks.Engine.Tests.Internal.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class SampleApiPostProcessingTests(PostgreSqlFixture fixture)
{
    private const string Account = "acc-001";
    private const string Untouched = "1500.00,0.00";

    private readonly SqlTestKit _kit = new(fixture);
    private readonly AdapterTestKit _adapter = new(fixture);

    [Fact]
    public async Task Evaluation_RefusesTheNonPositiveAmount_AcceptsThePositive_AndWritesNothing()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        using var engine = Engine(database);
        await using var session = await OpenAsync(engine);
        var ct = TestContext.Current.CancellationToken;

        var refused = await session.EvaluateAsync(WalletModule.Payment, new PaymentInput(Account, 0m), ct);
        var accepted = await session.EvaluateAsync(WalletModule.Payment, new PaymentInput(Account, 10m), ct);

        Assert.Contains(refused.Errors, error => error.Code == PaymentValidation.NonPositiveAmountCode);
        Assert.True(accepted.IsSuccess, EndToEndTestKit.Errors(accepted));
        Assert.True(accepted.Value);
        Assert.Equal(0L, await LogRowsAsync(database));
    }

    [Fact]
    public async Task PendingPayment_WithANonPositiveAmount_IsRefusedByTheValidation_BeforeTheDatabase()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        using var engine = Engine(database);
        await using var session = await OpenAsync(engine);

        var refused = await session.ExecutePendingAsync<PaymentInput, PaymentReserved>(
            WalletModule.Payment, new PaymentInput(Account, -5m), "pag-neg", TestContext.Current.CancellationToken);

        Assert.Equal(PaymentValidation.NonPositiveAmountCode, Assert.Single(refused.Errors).Code);
        Assert.Equal(0L, await LogRowsAsync(database));
        Assert.Equal(Untouched, await AccountAsync(database));
    }

    [Fact]
    public async Task FailingReceipt_UndoesThePayment_RecoversAsReversedWithoutReference_AndTheReplayReturnsBothErrors()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        using var engine = Engine(database);
        var input = new ReceiptPaymentInput(Account, 40m, FailReceipt: true);

        var failed = await ReceiptAsync(engine, input, "rec-001");
        var state = await RecoverAsync(engine, "rec-001");
        var replayed = await ReceiptAsync(engine, input, "rec-001");

        AssertBothErrors(failed);
        Assert.Equal(Untouched, await AccountAsync(database));
        Assert.True(state.IsSuccess, EndToEndTestKit.Errors(state));
        Assert.Equal(BksStatus.Reversed, state.Value!.Status);
        Assert.Null(state.Value.ReversalOf);
        Assert.Null(state.Value.ReversalTransactionId);
        AssertBothErrors(replayed);
    }

    [Fact]
    public async Task ReceiptThatSucceeds_DebitsThePayment()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        using var engine = Engine(database);

        var paid = await ReceiptAsync(engine, new ReceiptPaymentInput(Account, 40m), "rec-002");

        Assert.True(paid.IsSuccess, EndToEndTestKit.Errors(paid));
        Assert.Equal("1460.00,0.00", await AccountAsync(database));
    }

    [Fact]
    public async Task ReceiptPayment_WithANonPositiveAmount_IsRefusedByTheValidation_BeforeTheDatabase()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        using var engine = Engine(database);

        var refused = await ReceiptAsync(engine, new ReceiptPaymentInput(Account, 0m), "rec-zero");

        Assert.Equal(PaymentValidation.NonPositiveAmountCode, Assert.Single(refused.Errors).Code);
        Assert.Equal(0L, await LogRowsAsync(database));
        Assert.Equal(Untouched, await AccountAsync(database));
    }

    private static void AssertBothErrors<TOut>(BksResult<TOut> result)
    {
        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Code == PaymentReceipt.ReceiptFailedCode);
        Assert.Contains(result.Errors, error => error.Code == BksErrorCodes.CriticalPostProcessingFailed);
    }

    private static async Task<BksResult<PaymentReserved>> ReceiptAsync(ServiceProvider engine, ReceiptPaymentInput input, string key)
    {
        await using var session = await OpenAsync(engine);
        return await session.ExecuteAsync<ReceiptPaymentInput, PaymentReserved>(
            WalletModule.ReceiptPayment, input, key, TestContext.Current.CancellationToken);
    }

    private static async Task<BksResult<BksTransactionState>> RecoverAsync(ServiceProvider engine, string key)
    {
        await using var session = await OpenAsync(engine);
        return await session.RecoverByKeyAsync(WalletModule.ReceiptPayment, key, TestContext.Current.CancellationToken);
    }

    private static async Task<IBksSession> OpenAsync(ServiceProvider engine)
    {
        var opened = await engine.GetRequiredService<IBksSessionFactory>()
            .OpenAsync(new BksRequestHeader("dev-1", "wallet", "u-1", null, null, null), TestContext.Current.CancellationToken);
        Assert.True(opened.IsSuccess);
        return opened.Value!;
    }

    private static Task<long> LogRowsAsync(NpgsqlConnection database) =>
        SqlTestKit.ScalarAsync<long>(database, "SELECT count(*) FROM bks.business_log");

    private static Task<string> AccountAsync(NpgsqlConnection database) =>
        SqlTestKit.ScalarAsync<string>(database,
            $"SELECT balance::text || ',' || reserved::text FROM wallet.account WHERE tenant_id = 'demo' AND account_id = '{Account}'");

    private ServiceProvider Engine(NpgsqlConnection database)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddBksEngine(new BksEngineOptions
        {
            TenantId = SampleApiSqlTests.SampleTenant,
            Secrets = new Dictionary<string, string> { ["ConnectionString"] = _adapter.EngineConnectionString(database) },
        });
        services.AddSingleton(TimeProvider.System);
        services.AddBksReferenceDateProvider<CalendarReferenceDate>();
        services.AddWallet();
        return services.BuildServiceProvider();
    }
}
