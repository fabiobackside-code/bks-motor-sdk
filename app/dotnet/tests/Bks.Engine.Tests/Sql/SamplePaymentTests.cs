using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sample.Api.Transactions;
using Bks.Engine.Sample.Api.Wallet;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Internal.Database.PostgreSql;
using Bks.Engine.Tests.Internal.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class SamplePaymentTests(PostgreSqlFixture fixture)
{
    private const string Account = "acc-001";
    private const string Owner = "u-1";

    private readonly SqlTestKit _kit = new(fixture);
    private readonly AdapterTestKit _adapter = new(fixture);

    [Fact]
    public async Task PendingPayment_ReservesOnce_RefusesAnotherUser_AndDebitsOnceOnRepeatedConfirm()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        using var engine = Engine(database);
        var input = new PaymentInput(Account, 100m);

        var pending = await PendingAsync(engine, input, "pag-001");
        var resent = await PendingAsync(engine, input, "pag-001");

        Assert.True(pending.IsSuccess, EndToEndTestKit.Errors(pending));
        Assert.Equal("1500.00,100.00", await AccountAsync(database));
        Assert.Equal(pending.Value, resent.Value);
        Assert.Equal(pending.TransactionSeqLogId, resent.TransactionSeqLogId);
        var key = new BksTransactionKey(pending.TransactionSeqLogId!.Value, WalletModule.Payment);

        var stranger = await DecideAsync(engine, "u-2", key, "pag-001", Decision.Confirm);
        var confirmed = await DecideAsync(engine, Owner, key, "pag-001", Decision.Confirm);
        var again = await DecideAsync(engine, Owner, key, "pag-001", Decision.Confirm);

        Assert.Contains(stranger.Errors, error => error.Code == BksErrorCodes.DecisionHeaderMismatch);
        Assert.True(confirmed.IsSuccess, EndToEndTestKit.Errors(confirmed));
        Assert.Equal(confirmed.Value, again.Value);
        Assert.Equal("1400.00,0.00", await AccountAsync(database));
    }

    [Fact]
    public async Task CancelledPayment_ReleasesTheReservation_AndKeepsTheBalance()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        using var engine = Engine(database);

        var pending = await PendingAsync(engine, new PaymentInput(Account, 250m), "pag-002");
        Assert.True(pending.IsSuccess, EndToEndTestKit.Errors(pending));
        Assert.Equal("1500.00,250.00", await AccountAsync(database));

        var cancelled = await DecideAsync(engine, Owner,
            new BksTransactionKey(pending.TransactionSeqLogId!.Value, WalletModule.Payment), "pag-002", Decision.Cancel);

        Assert.True(cancelled.IsSuccess, EndToEndTestKit.Errors(cancelled));
        Assert.Equal("1500.00,0.00", await AccountAsync(database));
        Assert.Equal(0L, await SqlTestKit.ScalarAsync<long>(database, "SELECT count(*) FROM wallet.payment"));
    }

    [Fact]
    public async Task CancelOfTheConfirmedPayment_ReturnsTheDebitedAmount_AndLeavesNoReservation()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        const string payment = """{"account_id": "acc-001", "amount": 30}""";

        var executed = await PaymentAsync(database, SqlRoutines.ExecuteRegister, payment, null, null);
        var id = Assert.IsType<long>(executed["p_transaction_id"]);
        Assert.Equal(0, (await PaymentAsync(database, SqlRoutines.ConfirmRegister, "{}", id, null))["p_status"]);
        Assert.Equal("1470.00,0.00", await AccountAsync(database));

        var cancelled = await PaymentAsync(database, SqlRoutines.CancelRegister, SptConfirmedCancelTests.Errors, id, "Confirmed");

        Assert.Equal(0, cancelled["p_status"]);
        Assert.Equal("1500.00,0.00", await AccountAsync(database));
    }

    private static Task<IReadOnlyDictionary<string, object?>> PaymentAsync(
        NpgsqlConnection database, short action, string payload, long? id, string? expectedStatus) =>
        SqlRoutines.SptAsync(database, "wallet.spt_payment", action, null, payload, id,
            expectedStatus: expectedStatus, targetStatus: expectedStatus is null ? null : "Reversed", tenant: SampleApiSqlTests.SampleTenant);

    private static async Task<BksResult<PaymentReserved>> PendingAsync(ServiceProvider engine, PaymentInput input, string key)
    {
        await using var session = await OpenAsync(engine, Owner);
        return await session.ExecutePendingAsync<PaymentInput, PaymentReserved>(
            WalletModule.Payment, input, key, TestContext.Current.CancellationToken);
    }

    private static async Task<BksResult<PaymentReserved>> DecideAsync(
        ServiceProvider engine, string user, BksTransactionKey pending, string key, Decision decision)
    {
        await using var session = await OpenAsync(engine, user);
        var ct = TestContext.Current.CancellationToken;
        return decision == Decision.Confirm
            ? await session.ConfirmPendingAsync<PaymentReserved>(pending, key, ct)
            : await session.CancelPendingAsync<PaymentReserved>(pending, key, ct);
    }

    private static async Task<IBksSession> OpenAsync(ServiceProvider engine, string user)
    {
        var opened = await engine.GetRequiredService<IBksSessionFactory>()
            .OpenAsync(new BksRequestHeader("dev-1", "wallet", user, null, null, null), TestContext.Current.CancellationToken);
        Assert.True(opened.IsSuccess);
        return opened.Value!;
    }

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
