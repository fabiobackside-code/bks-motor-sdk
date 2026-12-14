using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Extensibility;
using Bks.Engine.Internal.Database.PostgreSql;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sessions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.DecisionTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.RecoveryTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class CloseUnknownTests(PostgreSqlFixture fixture)
{
    private const string Hello = """{"text": "olá"}""";

    private readonly EndToEndTestKit _kit = new(fixture);

    [Fact]
    public async Task AgedOrphanKey_IsClosedAsCancelled_With60708_AndTheResendRefuses()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await OpenKeyAsync(database, "r-10");
        await AgeAsync(database, "r-10");
        var trailBefore = await TrailAsync(database, "r-10");
        var logBefore = await CountAsync(database, "bks.business_log");
        _kit.Calls.Clear();
        using var spans = new RecoverySpans();

        var state = Succeeded(await CloseUnknownAsync(engine, Note, "r-10"));

        Assert.Equal(BksStatus.Cancelled, state.Status);
        Assert.Empty(state.AllowedActions);
        Assert.Equal(BksErrorCodes.ExecutionClosed, state.Steps[^1].Code);
        Assert.Equal("3,60708", await KeyStateAsync(database, "r-10"));
        var trail = await TrailAsync(database, "r-10");
        Assert.Equal(trailBefore.Count + 1, trail.Count);
        Assert.EndsWith(":3:60708", trail[^1], StringComparison.Ordinal);
        Assert.Equal(logBefore, await CountAsync(database, "bks.business_log"));
        Assert.Empty(_kit.Calls.Spt);
        Assert.NotEmpty(spans.Own);
        Assert.DoesNotContain(spans.Own, span => span.OperationName.StartsWith(BksDiagnostics.SptSpanPrefix, StringComparison.Ordinal));

        var resend = await NoteAsync(engine, "olá", "r-10");

        var error = Assert.Single(resend.Errors, item => item.Code == BksErrorCodes.ExecutionClosed);
        Assert.Equal(BksErrorType.Business, error.Type);
        Assert.Equal("execução encerrada sem gravação", error.Message);
        Assert.Empty(_kit.Calls.Spt);
    }

    [Theory]
    [InlineData("UserId")]
    [InlineData("DeviceId")]
    [InlineData("Channel")]
    public async Task AnotherHeader_IsRefused_NamingTheField_AndTheKeyStaysInProgress(string field)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await OpenKeyAsync(database, "r-11");
        await AgeAsync(database, "r-11");
        var before = await SnapshotAsync(database);
        var (header, value) = field switch
        {
            "UserId" => (SessionTestKit.ValidHeader with { UserId = "u-2" }, "u-2"),
            "DeviceId" => (SessionTestKit.ValidHeader with { DeviceId = "dev-2" }, "dev-2"),
            _ => (SessionTestKit.ValidHeader with { Channel = "kiosk" }, "kiosk"),
        };

        var result = await CloseUnknownAsync(engine, Note, "r-11", header);

        if (field == "Channel")
        {
            var missing = Assert.Single(result.Errors, item => item.Code == BksErrorCodes.TransactionNotFound);
            Assert.Equal(BksErrorType.Business, missing.Type);
        }
        else
        {
            var error = Assert.Single(result.Errors, item => item.Code == BksErrorCodes.DecisionHeaderMismatch);
            Assert.Equal(BksErrorType.Business, error.Type);
            Assert.Contains(field, error.Message, StringComparison.Ordinal);
            Assert.All(new[] { value, "u-1", "dev-1", "r-11" }, shown => Assert.DoesNotContain(shown, error.Message, StringComparison.Ordinal));
        }

        Assert.Equal("1,", await KeyStateAsync(database, "r-11"));
        Assert.Equal(before, await SnapshotAsync(database));
        Assert.Empty(_kit.Calls.Spt);
    }

    [Theory]
    [InlineData("new", BksStatus.Executing)]
    [InlineData("pending", BksStatus.Executed)]
    [InlineData("confirmed", BksStatus.Confirmed)]
    [InlineData("closed", BksStatus.Cancelled)]
    public async Task AnyStateButTheUnknownExecution_Refuses60707_NamingTheState_ChangingNothing(string kind, BksStatus status)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await PrepareAsync(engine, database, kind);
        var before = await SnapshotAsync(database);
        _kit.Calls.Clear();

        var result = await CloseUnknownAsync(engine, Note, "r-12");

        var error = Assert.Single(result.Errors, item => item.Code == BksErrorCodes.CloseRequiresUnknownExecution);
        Assert.Equal(BksErrorType.Business, error.Type);
        Assert.Contains(status.ToString(), error.Message, StringComparison.Ordinal);
        Assert.Equal(before, await SnapshotAsync(database));
        Assert.Empty(_kit.Calls.Spt);
    }

    [Fact]
    public async Task LateSpt_AfterTheClosing_Refuses60708_AndWritesNoLine()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await SqlRoutines.InstallTemplateAsync(database);
        await OpenKeyAsync(database, "r-13");
        await AgeAsync(database, "r-13");
        Succeeded(await CloseUnknownAsync(engine, Note, "r-13"));
        var before = await SnapshotAsync(database);

        var stage = await SqlRoutines.LogAsync(database, new LogCall(1, SqlRoutines.ExecuteRegister, "r-13", Input: Hello));
        var late = await SqlRoutines.SptAsync(database, SqlRoutines.TemplateSpt, SqlRoutines.ExecuteRegister, "r-13", Hello);

        Assert.Equal(0, stage["p_rows"]);
        SptStageOneRefusalTests.AssertRefusal(late, BksErrorCodes.ExecutionClosed);
        Assert.Equal(0L, await CountAsync(database, "bks.business_log", "idempotency_key = 'r-13'"));
        Assert.Equal(before, await SnapshotAsync(database));
    }

    [Fact]
    public async Task LateSpt_WithTheKeyInProgress_InsertsTheLine_AsToday()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await SqlRoutines.InstallTemplateAsync(database);
        await OpenKeyAsync(database, "r-13b");
        await AgeAsync(database, "r-13b");

        var executed = await SqlRoutines.SptAsync(database, SqlRoutines.TemplateSpt, SqlRoutines.ExecuteRegister, "r-13b", Hello);

        Assert.Equal(0, executed["p_status"]);
        Assert.Equal(1L, await CountAsync(database, "bks.business_log", "idempotency_key = 'r-13b'"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task BlankKey_Refuses40007_BeforeReading(string? key)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var before = await SnapshotAsync(database);

        var result = await CloseUnknownAsync(engine, Note, key);

        PipelineTestKit.AssertFailure(result, BksErrorType.Contract, BksErrorCodes.IdempotencyKeyRequired);
        Assert.Equal(before, await SnapshotAsync(database));
    }

    [Fact]
    public async Task TwoSimultaneousCalls_CloseOnce_AndTheOtherRefuses60707WithCancelled()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        var gate = new ReadGate(2);
        using var engine = _kit.Engine(database, configure: services =>
        {
            services.AddScoped<PostgreSqlTransactionLogReader>();
            services.AddScoped<ITransactionLogReader>(provider => new GatedReader(provider.GetRequiredService<PostgreSqlTransactionLogReader>(), gate));
        });
        await OpenKeyAsync(database, "r-e4");
        await AgeAsync(database, "r-e4");

        var results = await Task.WhenAll(CloseUnknownAsync(engine, Note, "r-e4"), CloseUnknownAsync(engine, Note, "r-e4"));

        var closed = Assert.Single(results, result => result.IsSuccess);
        Assert.Equal(BksStatus.Cancelled, closed.Value!.Status);
        var refused = Assert.Single(results, result => !result.IsSuccess);
        var error = Assert.Single(refused.Errors, item => item.Code == BksErrorCodes.CloseRequiresUnknownExecution);
        Assert.Contains(nameof(BksStatus.Cancelled), error.Message, StringComparison.Ordinal);
        Assert.Equal("3,60708", await KeyStateAsync(database, "r-e4"));
        var trail = await TrailAsync(database, "r-e4");
        Assert.Single(trail, step => step.EndsWith(":3:60708", StringComparison.Ordinal));
    }

    [Fact]
    public async Task LogLineAppearingAfterTheRead_Refuses60707_NamingExecuted_AndTheKeyStaysInProgress()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        var inserted = false;
        using var engine = _kit.Engine(database, configure: services =>
        {
            services.AddScoped<PostgreSqlTransactionLogReader>();
            services.AddScoped<ITransactionLogReader>(provider => new HookedReader(provider.GetRequiredService<PostgreSqlTransactionLogReader>(), async () =>
            {
                if (inserted)
                {
                    return;
                }

                inserted = true;
                await SqlTestKit.ExecuteAsync(database, """
                    INSERT INTO bks.business_log (tenant_id, transaction_id, channel, idempotency_key, user_id, device_id, transaction_code, status)
                    VALUES ('acme', 9001, 'wallet', 'r-race', 'u-1', 'dev-1', 'SAMPLE.NOTE', 'P')
                    """);
            }));
        });
        await OpenKeyAsync(database, "r-race");
        await AgeAsync(database, "r-race");
        var trailBefore = await TrailAsync(database, "r-race");

        var result = await CloseUnknownAsync(engine, Note, "r-race");

        Assert.True(inserted);
        var error = Assert.Single(result.Errors, item => item.Code == BksErrorCodes.CloseRequiresUnknownExecution);
        Assert.Contains(nameof(BksStatus.Executed), error.Message, StringComparison.Ordinal);
        Assert.Equal("1,", await KeyStateAsync(database, "r-race"));
        Assert.Equal(trailBefore, await TrailAsync(database, "r-race"));
    }

    [Fact]
    public async Task KeyThatDoesNotExist_Refuses60706_WithTheWordKey_NeverTheValue()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await CloseUnknownAsync(engine, Note, "r-10-inexistente");

        var error = Assert.Single(result.Errors, item => item.Code == BksErrorCodes.TransactionNotFound);
        Assert.Equal("não há transação chave com esse código", error.Message);
    }

    [Fact]
    public async Task CodeWithoutLog_Refuses40011_AndUnregisteredCodeRefuses()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var noLog = await CloseUnknownAsync(engine, NoLog, "r-10b");
        var unknown = await CloseUnknownAsync(engine, "SAMPLE.NOT.REGISTERED", "r-10b");

        PipelineTestKit.AssertFailure(noLog, BksErrorType.Contract, BksErrorCodes.OperationRequiresLog);
        Assert.Contains(unknown.Errors, error => error.Code == BksErrorCodes.TransactionNotRegistered);
    }

    [Fact]
    public async Task SessionWithoutAuthorization_IsRefusedAsTheExecutionWouldRefuse()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        var authorizer = new RecordingAuthorizer("negado");
        using var engine = _kit.Engine(database, configure: services => services.AddSingleton<IBksAuthorizer>(authorizer));
        await OpenKeyAsync(database, "r-10c");
        await AgeAsync(database, "r-10c");

        var result = await CloseUnknownAsync(engine, Note, "r-10c");

        Assert.Contains(result.Errors, error => error.Type == BksErrorType.Security && error.Code == BksErrorCodes.NotAuthorized);
        Assert.Equal("1,", await KeyStateAsync(database, "r-10c"));
    }

    private async Task PrepareAsync(Microsoft.Extensions.DependencyInjection.ServiceProvider engine, Npgsql.NpgsqlConnection database, string kind)
    {
        switch (kind)
        {
            case "new":
                await OpenKeyAsync(database, "r-12");
                break;
            case "pending":
                Assert.True((await PendingAsync(engine, "olá", "r-12")).IsSuccess);
                break;
            case "confirmed":
                Assert.True((await NoteAsync(engine, "olá", "r-12")).IsSuccess);
                break;
            default:
                await OpenKeyAsync(database, "r-12");
                await AgeAsync(database, "r-12");
                Succeeded(await CloseUnknownAsync(engine, Note, "r-12"));
                break;
        }
    }

    private sealed class ReadGate(int parties)
    {
        private readonly TaskCompletionSource _open = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _arrived;

        public Task ArriveAsync()
        {
            var order = Interlocked.Increment(ref _arrived);
            if (order == parties)
            {
                _open.TrySetResult();
            }

            return order <= parties ? _open.Task.WaitAsync(TimeSpan.FromSeconds(30)) : Task.CompletedTask;
        }
    }

    private sealed class HookedReader(ITransactionLogReader inner, Func<Task> afterKeyRead) : ITransactionLogReader
    {
        public Task<BksResult<RecordedTransaction?>> ReadAsync(string tenantId, long transactionSeqLogId, CancellationToken ct) =>
            inner.ReadAsync(tenantId, transactionSeqLogId, ct);

        public async Task<BksResult<KeyedRead>> ReadByKeyAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct)
        {
            var read = await inner.ReadByKeyAsync(tenantId, channel, idempotencyKey, ct);
            await afterKeyRead();
            return read;
        }

        public Task<BksResult<IReadOnlyList<KeyStep>>> ReadTrailAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct) =>
            inner.ReadTrailAsync(tenantId, channel, idempotencyKey, ct);
    }

    private sealed class GatedReader(ITransactionLogReader inner, ReadGate gate) : ITransactionLogReader
    {
        public Task<BksResult<RecordedTransaction?>> ReadAsync(string tenantId, long transactionSeqLogId, CancellationToken ct) =>
            inner.ReadAsync(tenantId, transactionSeqLogId, ct);

        public async Task<BksResult<KeyedRead>> ReadByKeyAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct)
        {
            var read = await inner.ReadByKeyAsync(tenantId, channel, idempotencyKey, ct);
            await gate.ArriveAsync();
            return read;
        }

        public Task<BksResult<IReadOnlyList<KeyStep>>> ReadTrailAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct) =>
            inner.ReadTrailAsync(tenantId, channel, idempotencyKey, ct);
    }
}
