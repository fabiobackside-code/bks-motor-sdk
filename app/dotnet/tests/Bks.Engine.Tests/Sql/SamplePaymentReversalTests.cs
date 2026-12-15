using System;
using System.Collections.Generic;
using System.Linq;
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
public sealed class SamplePaymentReversalTests(PostgreSqlFixture fixture)
{
    private const string Account = "acc-001";
    private const string Owner = "u-1";

    private readonly SqlTestKit _kit = new(fixture);
    private readonly AdapterTestKit _adapter = new(fixture);

    [Fact]
    public async Task PaymentFlow_RecoversThePending_ReversesTheConfirmed_RefusesTheSecondReversal_AndRecoversTheReversed()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        using var engine = Engine(database);
        var ct = TestContext.Current.CancellationToken;

        var pending = await ExecuteAsync(engine, session =>
            session.ExecutePendingAsync<PaymentInput, PaymentReserved>(WalletModule.Payment, new PaymentInput(Account, 100m), "pag-r-1", ct));
        Assert.True(pending.IsSuccess, EndToEndTestKit.Errors(pending));
        var payment = new BksTransactionKey(pending.TransactionSeqLogId!.Value, WalletModule.Payment);

        var recovered = await ExecuteAsync(engine, session => session.RecoverAsync(payment, ct));
        Assert.True(recovered.IsSuccess, EndToEndTestKit.Errors(recovered));
        Assert.Equal(BksStatus.Executed, recovered.Value!.Status);
        Assert.Equal([BksAllowedAction.Confirm, BksAllowedAction.Cancel], recovered.Value.AllowedActions.ToArray());

        var confirmed = await ExecuteAsync(engine, session => session.ConfirmPendingAsync<PaymentReserved>(payment, "pag-r-1", ct));
        Assert.True(confirmed.IsSuccess, EndToEndTestKit.Errors(confirmed));
        Assert.Equal("1400.00", await BalanceAsync(database));

        var reversed = await ReverseAsync(engine, payment, "est-r-1");
        Assert.True(reversed.IsSuccess, EndToEndTestKit.Errors(reversed));
        Assert.Equal(new PaymentRefunded(reversed.TransactionSeqLogId!.Value, Account, 100m), reversed.Value);
        Assert.Equal("1500.00", await BalanceAsync(database));

        var again = await ReverseAsync(engine, payment, "est-r-2");
        Assert.False(again.IsSuccess);
        Assert.Contains(again.Errors, error => error.Code == 60603);
        Assert.Equal("1500.00", await BalanceAsync(database));

        var final = await ExecuteAsync(engine, session => session.RecoverAsync(payment, ct));
        Assert.True(final.IsSuccess, EndToEndTestKit.Errors(final));
        Assert.Equal(BksStatus.Reversed, final.Value!.Status);
        Assert.Equal(reversed.TransactionSeqLogId, final.Value.ReversalTransactionId);
    }

    private static Task<BksResult<PaymentRefunded>> ReverseAsync(ServiceProvider engine, BksTransactionKey original, string key) =>
        ExecuteAsync(engine, session => session.ReverseAsync<PaymentReversalInput, PaymentRefunded>(
            WalletModule.PaymentReversal, original, new PaymentReversalInput(), key, TestContext.Current.CancellationToken));

    private static async Task<BksResult<T>> ExecuteAsync<T>(ServiceProvider engine, Func<IBksSession, Task<BksResult<T>>> call)
    {
        var opened = await engine.GetRequiredService<IBksSessionFactory>()
            .OpenAsync(new BksRequestHeader("dev-1", "wallet", Owner, null, null, null), TestContext.Current.CancellationToken);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        return await call(session);
    }

    private static Task<string> BalanceAsync(NpgsqlConnection database) =>
        SqlTestKit.ScalarAsync<string>(database,
            $"SELECT balance::text FROM wallet.account WHERE tenant_id = 'demo' AND account_id = '{Account}'");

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
