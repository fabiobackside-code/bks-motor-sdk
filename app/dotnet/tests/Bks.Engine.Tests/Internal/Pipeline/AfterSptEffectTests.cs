using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class AfterSptEffectTests(PostgreSqlFixture fixture)
{
    private const string ConfirmFails = "TEST.AFTER.CONFIRM.FAILS";
    private const string ConfirmThrows = "TEST.AFTER.CONFIRM.THROWS";
    private const string ConfirmCancelled = "TEST.AFTER.CONFIRM.CANCELLED";
    private const string CancelFails = "TEST.AFTER.CANCEL.FAILS";
    private const string CancelThrows = "TEST.AFTER.CANCEL.THROWS";

    private readonly EndToEndTestKit _kit = new(fixture);
    private readonly AfterSptProbe _probe = new();

    public static TheoryData<string, string> AfterConfirm => new()
    {
        { ConfirmFails, "c-23-a" },
        { ConfirmThrows, "c-23-b" },
        { ConfirmCancelled, "c-23-c" },
    };

    public static TheoryData<string, string> AfterCancel => new()
    {
        { CancelFails, "c-24-a" },
        { CancelThrows, "c-24-b" },
    };

    [Theory]
    [MemberData(nameof(AfterConfirm))]
    public async Task FailureAfterTheConfirmSpt_ReturnsTheSptOutput_WithoutCancel_AndMarksTheSpan(string code, string key)
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);
        using var spans = new SpanCapture();
        using var test = new Activity("test-23").Start();

        var result = await NoteAsync(engine, "olá", key, code, _probe.Cancellation.Token);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.NotNull(result.TransactionSeqLogId);
        Assert.Equal(result.TransactionSeqLogId, result.Value!.TransactionSeqLogId);
        Assert.DoesNotContain(_kit.Calls.Masks, mask => (mask & 8) != 0);
        Assert.Equal("C,-", await LogStateAsync(database, result.TransactionSeqLogId));
        Assert.Equal("2,", await KeyStateAsync(database, key));
        Assert.Contains(spans.Stopped.ToList(), span =>
            span.TraceId == test.TraceId && span.OperationName == BksDiagnostics.Step40SpanName && span.Status == ActivityStatusCode.Error);
    }

    [Theory]
    [MemberData(nameof(AfterCancel))]
    public async Task FailureAfterTheCancelSpt_ReturnsOnlyTheCause_AndTheLineIsUndone(string code, string key)
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);

        var result = await NoteAsync(engine, "olá", key, code);

        Assert.False(result.IsSuccess);
        var cause = Assert.Single(result.Errors);
        Assert.Equal((BksErrorType.Business, 62903), (cause.Type, cause.Code));
        Assert.Equal("P,R", await LogStateAsync(database, result.TransactionSeqLogId));
        Assert.Equal("3,62903", await KeyStateAsync(database, key));
    }

    private async Task<NpgsqlConnection> DatabaseAsync()
    {
        var database = await _kit.CreateDatabaseAsync();
        foreach (var code in new[] { ConfirmFails, ConfirmThrows, ConfirmCancelled, CancelFails, CancelThrows })
        {
            await WriteCatalogAsync(database, code);
        }

        return database;
    }

    private ServiceProvider Engine(NpgsqlConnection database) => _kit.Engine(database, configure: services => services
        .AddSingleton(_probe)
        .AddBksTransaction<NoteText, NoteEnvelope, Created>(ConfirmFails, NoteOf<FailingAfterConfirm>)
        .AddBksTransaction<NoteText, NoteEnvelope, Created>(ConfirmThrows, NoteOf<ThrowingAfterConfirm>)
        .AddBksTransaction<NoteText, NoteEnvelope, Created>(ConfirmCancelled, NoteOf<CancelledAfterConfirm>)
        .AddBksTransaction<NoteText, NoteEnvelope, Created>(CancelFails, NoteOf<FailingAfterCancel>)
        .AddBksTransaction<NoteText, NoteEnvelope, Created>(CancelThrows, NoteOf<ThrowingAfterCancel>));

    private static void NoteOf<TExecutor>(BksTransactionBuilder<NoteText, NoteEnvelope, Created> note)
        where TExecutor : BksExecutor<NoteEnvelope, Created> =>
        note.Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<TExecutor>();

    private static BksError Refusal(int code) => new(BksErrorType.Business, BksErrorOrigin.Application, code, "recusa depois da spt");

    private sealed class AfterSptProbe
    {
        public CancellationTokenSource Cancellation { get; } = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
    }

    private abstract class ApprovingNoteBase : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));
    }

    private sealed class FailingAfterConfirm : ApprovingNoteBase
    {
        protected override async Task<BksResult<Created>> ConfirmAsync(
            NoteEnvelope envelope, Created output, BksSptCall<Created> persist, CancellationToken ct)
        {
            await persist(ct);
            return BksResult<Created>.Failure(Refusal(62906));
        }
    }

    private sealed class ThrowingAfterConfirm : ApprovingNoteBase
    {
        protected override async Task<BksResult<Created>> ConfirmAsync(
            NoteEnvelope envelope, Created output, BksSptCall<Created> persist, CancellationToken ct)
        {
            await persist(ct);
            throw new InvalidOperationException("falha do executor depois da spt do Confirm");
        }
    }

    private sealed class CancelledAfterConfirm(AfterSptProbe probe) : ApprovingNoteBase
    {
        protected override async Task<BksResult<Created>> ConfirmAsync(
            NoteEnvelope envelope, Created output, BksSptCall<Created> persist, CancellationToken ct)
        {
            await persist(ct);
            await probe.Cancellation.CancelAsync();
            ct.ThrowIfCancellationRequested();
            return BksResult<Created>.Failure(Refusal(62906));
        }
    }

    private abstract class FailingAfterExecuteBase : ApprovingNoteBase
    {
        protected override async Task<BksResult<Created>> ExecuteAsync(NoteEnvelope envelope, BksSptCall<Created> persist, CancellationToken ct)
        {
            await persist(ct);
            return BksResult<Created>.Failure(Refusal(62903));
        }
    }

    private sealed class FailingAfterCancel : FailingAfterExecuteBase
    {
        protected override async Task<BksResult<Created>> CancelAsync(
            NoteEnvelope envelope, BksError cause, BksSptCall<Created> persist, CancellationToken ct)
        {
            await persist(ct);
            return BksResult<Created>.Failure(Refusal(62907));
        }
    }

    private sealed class ThrowingAfterCancel : FailingAfterExecuteBase
    {
        protected override async Task<BksResult<Created>> CancelAsync(
            NoteEnvelope envelope, BksError cause, BksSptCall<Created> persist, CancellationToken ct)
        {
            await persist(ct);
            throw new InvalidOperationException("falha do executor depois da spt do Cancel");
        }
    }
}
