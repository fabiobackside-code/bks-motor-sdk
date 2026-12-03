using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sessions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.ExecutorTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

public sealed class ExecutorFlowTests
{
    private const string Probed = "NOTE.PROBED";
    private const string Receipted = "NOTE.RECEIPT";
    private const string TwiceExecute = "NOTE.TWICE.EXECUTE";
    private const string TwiceValidate = "NOTE.TWICE.VALIDATE";
    private const string ThrowingRule = "NOTE.THROWING.RULE";
    private const string ThrowingEnvelope = "NOTE.THROWING.ENVELOPE";

    [Fact]
    public async Task ScopedDependency_IsOnePerSession()
    {
        var probes = new ProbeLog();
        using var provider = Build(new RecordingRunner(), configure: services => services
            .AddSingleton(probes)
            .AddScoped<ScopedProbe>()
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Probed, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<ProbedExecutor>()));

        foreach (var key in new[] { "k-a", "k-b" })
        {
            var opened = await SessionTestKit.OpenAsync(provider);
            await using var session = opened.Value!;
            Assert.True((await session.ExecuteAsync<NoteInput, NoteOutput>(Probed, Hello, $"{key}-1", Ct)).IsSuccess);
            Assert.True((await session.ExecuteAsync<NoteInput, NoteOutput>(Probed, Hello, $"{key}-2", Ct)).IsSuccess);
        }

        Assert.Equal(4, probes.Seen.Count);
        Assert.Same(probes.Seen[0], probes.Seen[1]);
        Assert.Same(probes.Seen[2], probes.Seen[3]);
        Assert.NotSame(probes.Seen[0], probes.Seen[2]);
    }

    [Fact]
    public async Task TheNote_CallsValidateExecuteAndConfirm_WithMasksAndStates()
    {
        var runner = new RecordingRunner();
        using var provider = Build(runner);

        var result = await ExecuteAsync<NoteOutput>(provider, "k-1");

        Assert.True(result.IsSuccess);
        Assert.Collection(
            runner.Calls,
            call => AssertCall(call, 1, 0, null, null),
            call => AssertCall(call, 18, 0, null, "Executed"),
            call => AssertCall(call, 20, RecordingRunner.GeneratedId, "Executed", "Confirmed"));
        Assert.All(runner.Calls, call => AssertRuleContext(call, ruleInSpt: false));
    }

    [Theory]
    [InlineData(null, 41L, null)]
    [InlineData("""{"receipt": "r-1"}""", null, "r-1")]
    public async Task EmptyConfirmOutput_InheritsTheExecuteOutput(string? confirmOut, long? transactionId, string? receipt)
    {
        var runner = new RecordingRunner
        {
            Respond = call => RecordingRunner.Has(call, BksAction.Execute)
                ? new SptOutcome(0, """{"transaction_id": 41}""", null, RecordingRunner.GeneratedId)
                : RecordingRunner.Has(call, BksAction.Confirm)
                    ? new SptOutcome(0, confirmOut, null, call.TransactionSeqLogId)
                    : RecordingRunner.Ok(call),
        };
        using var provider = Build(runner, configure: services => services
            .AddBksTransaction<NoteInput, ReceiptEnvelope, NoteReceipt>(Receipted, note => note
                .Envelope((seed, input) => new ReceiptEnvelope(seed, input)).Executor<ReceiptExecutor>()));

        var result = await ExecuteAsync<NoteReceipt>(provider, "k-1", Receipted);

        Assert.True(result.IsSuccess);
        Assert.Equal(new NoteReceipt(transactionId, receipt), result.Value);
    }

    [Theory]
    [InlineData(TwiceExecute, BksAction.Execute, false)]
    [InlineData(TwiceValidate, BksAction.Validate, false)]
    [InlineData(TwiceExecute, BksAction.Execute, true)]
    public async Task SecondCallInTheSameAction_Returns50202_AndReachesTheSptOnce(string code, BksAction action, bool read)
    {
        var runner = new RecordingRunner();
        using var provider = Build(runner, read ? ReadRow() : null, configure: services => services
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(TwiceExecute, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<TwiceExecuteExecutor>())
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(TwiceValidate, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<TwiceValidateExecutor>()));

        var result = await ExecuteAsync<NoteOutput>(provider, "k-1", code);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Type == BksErrorType.Infrastructure && error.Code == 50202);
        Assert.Equal(1, runner.CountOf(action));
    }

    [Theory]
    [InlineData(ThrowingEnvelope)]
    [InlineData(ThrowingRule)]
    public async Task ConsumerException_BeforeTheExecute_Returns50002(string code)
    {
        var runner = new RecordingRunner();
        using var provider = Build(runner, configure: services => RegisterThrowing(services, () => new InvalidOperationException("quebrou")));

        var result = await ExecuteAsync<NoteOutput>(provider, "k-1", code);

        AssertFailure(result, BksErrorType.Infrastructure, 50002);
        Assert.Equal(0, runner.CountOf(BksAction.Execute));
    }

    [Theory]
    [InlineData(ThrowingEnvelope)]
    [InlineData(ThrowingRule)]
    public async Task ConsumerCancellation_BeforeTheExecute_Propagates(string code)
    {
        var runner = new RecordingRunner();
        using var provider = Build(runner, configure: services => RegisterThrowing(services, () => new OperationCanceledException()));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ExecuteAsync<NoteOutput>(provider, "k-1", code));
        Assert.Equal(0, runner.CountOf(BksAction.Execute));
        Assert.Equal(code == ThrowingRule ? 1 : 0, runner.CountOf(BksAction.Validate));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static void AssertCall(SptCall call, int mask, long transactionId, string? expected, string? target)
    {
        Assert.Equal(mask, call.Action);
        Assert.Equal(transactionId, call.TransactionSeqLogId);
        Assert.Equal(expected, call.ExpectedStatus);
        Assert.Equal(target, call.TargetStatus);
    }

    private static void RegisterThrowing(IServiceCollection services, Func<Exception> exception)
    {
        services.AddSingleton(new ThrowingRuleExecutor.Thrower(exception));
        services
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(ThrowingEnvelope, note => note
                .Envelope((seed, input) => throw exception()).Executor<NoteExecutor>())
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(ThrowingRule, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<ThrowingRuleExecutor>());
    }

    internal sealed class ProbeLog
    {
        public List<ScopedProbe> Seen { get; } = [];
    }

    internal sealed class ScopedProbe;

    internal sealed class ProbedExecutor(ScopedProbe probe, ProbeLog log) : BksTransactionalExecutor<NoteEnvelope, NoteOutput, NoteOutput>
    {
        protected override Task<BksResult<NoteOutput>> ApplyRuleAsync(NoteEnvelope envelope, NoteOutput validation, CancellationToken ct)
        {
            log.Seen.Add(probe);
            return Task.FromResult(BksResult<NoteOutput>.Success(validation));
        }
    }

    internal sealed record NoteReceipt(
        [property: JsonPropertyName("transaction_id")] long? TransactionSeqLogId,
        [property: JsonPropertyName("receipt")] string? Receipt);

    internal sealed class ReceiptEnvelope(BksEnvelopeSeed seed, NoteInput input) : BksTransactionEnvelope<NoteReceipt>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { input.Text });
    }

    internal sealed class ReceiptExecutor : BksTransactionalExecutor<ReceiptEnvelope, NoteReceipt, NoteReceipt>
    {
        protected override Task<BksResult<NoteReceipt>> ApplyRuleAsync(ReceiptEnvelope envelope, NoteReceipt validation, CancellationToken ct) =>
            Task.FromResult(BksResult<NoteReceipt>.Success(validation));
    }

    internal sealed class TwiceExecuteExecutor : BksTransactionalExecutor<NoteEnvelope, NoteOutput, NoteOutput>
    {
        protected override Task<BksResult<NoteOutput>> ApplyRuleAsync(NoteEnvelope envelope, NoteOutput validation, CancellationToken ct) =>
            Task.FromResult(BksResult<NoteOutput>.Success(validation));

        protected override async Task<BksResult<NoteOutput>> ExecuteAsync(NoteEnvelope envelope, BksSptCall<NoteOutput> persist, CancellationToken ct)
        {
            await persist(ct);
            return await persist(ct);
        }
    }

    internal sealed class TwiceValidateExecutor : BksTransactionalExecutor<NoteEnvelope, NoteOutput, NoteOutput>
    {
        protected override Task<BksResult<NoteOutput>> ApplyRuleAsync(NoteEnvelope envelope, NoteOutput validation, CancellationToken ct) =>
            Task.FromResult(BksResult<NoteOutput>.Success(validation));

        protected override async Task<BksResult<NoteOutput>> ValidateAsync(NoteEnvelope envelope, BksSptCall<NoteOutput> query, CancellationToken ct)
        {
            await query(ct);
            return await query(ct);
        }
    }

    internal sealed class ThrowingRuleExecutor(ThrowingRuleExecutor.Thrower thrower) : BksTransactionalExecutor<NoteEnvelope, NoteOutput, NoteOutput>
    {
        protected override Task<BksResult<NoteOutput>> ApplyRuleAsync(NoteEnvelope envelope, NoteOutput validation, CancellationToken ct) =>
            throw thrower.Create();

        internal sealed record Thrower(Func<Exception> Create);
    }
}
