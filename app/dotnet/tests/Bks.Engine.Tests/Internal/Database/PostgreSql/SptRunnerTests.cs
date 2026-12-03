using System;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Database.PostgreSql.AdapterTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Internal.Database.PostgreSql;

[Collection(PostgreSqlCollection.Name)]
public sealed class SptRunnerTests(PostgreSqlFixture fixture)
{
    private const string Sleep = "TEST.SLEEP";
    private const string NoConfirmBlock = "TEST.NO.CONFIRM.BLOCK";

    private readonly AdapterTestKit _kit = new(fixture);

    [Fact]
    public async Task TimeoutOfOneSecond_Returns50104_WithoutCompensating_AndLeavesTheKeyAt1()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, Sleep, "bks_test.spt_test_sleep", timeoutSeconds: 1);
        using var engine = SleepEngine(_kit.EngineConnectionString(database));

        var result = await RunAsync(engine, "k-39-1", Sleep);

        AssertFailure(result, BksErrorType.Infrastructure, 50104);
        Assert.Equal(1, await KeyStatusAsync(database, "k-39-1"));
    }

    [Fact]
    public async Task TimeoutZero_HasNoLimit()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, Sleep, "bks_test.spt_test_sleep", timeoutSeconds: 0);
        using var engine = SleepEngine(_kit.EngineConnectionString(database));

        var result = await RunAsync(engine, "k-39-0", Sleep);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(error => $"{error.Code} {error.Message}")));
    }

    [Fact]
    public async Task ActionWithoutABlock_IsANoOp_AndTheLogIsConfirmed()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, NoConfirmBlock, "bks_test.spt_test_no_confirm_block");
        using var engine = EngineOver(_kit.EngineConnectionString(database), services => services
            .AddBksTransactionOf(NoConfirmBlock));

        var result = await RunAsync(engine, "k-41", NoConfirmBlock);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(error => $"{error.Code} {error.Message}")));
        Assert.True(await SqlTestKit.ScalarAsync<bool>(database, $"""
            SELECT status = 'C' AND reversed_at IS NULL FROM bks.business_log WHERE transaction_id = {result.TransactionSeqLogId}
            """));
    }

    [Fact]
    public async Task Runner_ReturnsTheSptState_AndLeavesTheContextAsItWas()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await SqlRoutines.WriteKeyAsync(database, "k-43", 1);
        using var engine = EngineOver(_kit.EngineConnectionString(database));
        await using var session = await OpenAsync(engine);
        var runner = session.Services.GetRequiredService<ISptRunner>();
        var context = NoteContext("k-43");
        var before = context with { };

        var outcome = await runner.RunAsync(
            new SptCall(context, SampleNote, (int)BksAction.Execute | 16, 0, null, "Executed",
                """{"bks":{"rule_in_spt":false}}""", """{"text":"olá"}""", 30),
            TestContext.Current.CancellationToken);

        Assert.True(outcome.IsSuccess);
        Assert.Equal(0, outcome.Value!.Status);
        Assert.NotNull(outcome.Value.PayloadOut);
        Assert.Null(outcome.Value.Error);
        Assert.True(outcome.Value.TransactionSeqLogId > 0);
        Assert.Equal(before, context);
    }

    private static Microsoft.Extensions.DependencyInjection.ServiceProvider SleepEngine(string connectionString) =>
        EngineOver(connectionString, services => services.AddBksTransactionOf(Sleep));

    private static BksTransactionContext NoteContext(string key) => new()
    {
        TenantId = SqlRoutines.Tenant,
        UserId = "u-1",
        Channel = SqlRoutines.Channel,
        DeviceId = "dev-1",
        TransactionCode = SqlRoutines.TransactionCode,
        IdempotencyKey = key,
        ReferenceDate = SqlRoutines.ReferenceDate,
        CorrelationId = Guid.CreateVersion7(),
        Mode = BksExecutionMode.Complete,
    };
}
