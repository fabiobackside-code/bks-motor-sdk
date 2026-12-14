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
    private const string RefusingRule = "NOTE.REFUSING.RULE";
    private const string Counted = "NOTE.COUNTED";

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

    [Fact]
    public async Task ConsumerException_InTheRule_FailsTheKeyWith50002()
    {
        var flow = new FlowLog();
        var runner = new RecordingRunner(flow);
        using var provider = Build(runner, keys: new RecordingKeyStore(flow),
            configure: services => RegisterThrowing(services, () => new InvalidOperationException("quebrou")));

        var result = await ExecuteAsync<NoteOutput>(provider, "k-r01", ThrowingRule);

        AssertFailure(result, BksErrorType.Infrastructure, 50002);
        Assert.Contains("key-fail:k-r01:50002", flow.Events);
    }

    [Theory]
    [InlineData(ThrowingEnvelope)]
    [InlineData(ThrowingRule)]
    public async Task ConsumerTimeout_BeforeTheExecute_Returns50002(string code)
    {
        var flow = new FlowLog();
        var runner = new RecordingRunner(flow);
        using var provider = Build(runner, keys: new RecordingKeyStore(flow),
            configure: services => RegisterThrowing(services, () => new TaskCanceledException("tempo limite do cliente")));

        var result = await ExecuteAsync<NoteOutput>(provider, "k-r02", code);

        AssertFailure(result, BksErrorType.Infrastructure, 50002);
        Assert.Equal(0, runner.CountOf(BksAction.Execute));
        Assert.Equal(code == ThrowingRule, flow.Events.Contains("key-fail:k-r02:50002"));
    }

    [Theory]
    [InlineData(ThrowingEnvelope)]
    [InlineData(ThrowingRule)]
    public async Task CallCancellation_BeforeTheExecute_Propagates(string code)
    {
        var runner = new RecordingRunner();
        using var call = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        using var provider = Build(runner, configure: services => RegisterThrowing(services, () =>
        {
            call.Cancel();
            return new OperationCanceledException(call.Token);
        }));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ExecuteAsync<NoteOutput>(provider, "k-1", code, call.Token));
        Assert.Equal(0, runner.CountOf(BksAction.Execute));
    }

    [Fact]
    public async Task ExecuteThatThrowsInTheRunner_LeavesTheKeyOpen()
    {
        var flow = new FlowLog();
        var runner = new RecordingRunner(flow)
        {
            Respond = call => RecordingRunner.Has(call, BksAction.Execute) ? throw new TimeoutException("rede") : RecordingRunner.Ok(call),
        };
        using var provider = Build(runner, keys: new RecordingKeyStore(flow));

        var result = await ExecuteAsync<NoteOutput>(provider, "k-r01b");

        AssertFailure(result, BksErrorType.Infrastructure, 50002);
        Assert.DoesNotContain(flow.Events, entry => entry.StartsWith("key-fail", StringComparison.Ordinal));
    }

    [Fact]
    public async Task FailingKeyWrite_KeepsTheBusinessError()
    {
        var flow = new FlowLog();
        using var provider = Build(new RecordingRunner(flow), keys: new RecordingKeyStore(flow) { FailThrows = true },
            configure: services => services.AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(RefusingRule, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<RefusingRuleExecutor>()));

        var result = await ExecuteAsync<NoteOutput>(provider, "k-r09", RefusingRule);

        Assert.Equal(RefusingRuleExecutor.Code, result.Errors[0].Code);
    }

    [Fact]
    public async Task KeyAwaitingDecision_IsWrittenWithoutTheCallToken()
    {
        var flow = new FlowLog();
        var keys = new RecordingKeyStore(flow);
        using var provider = Build(new RecordingRunner(flow), keys: keys);
        using var call = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        var opened = await SessionTestKit.OpenAsync(provider);
        await using var session = opened.Value!;

        var result = await session.ExecutePendingAsync<NoteInput, NoteOutput>(Note, Hello, "k-r09-p", call.Token);

        Assert.True(result.IsSuccess);
        Assert.Contains(flow.Events, entry => entry.StartsWith("key-await:k-r09-p", StringComparison.Ordinal));
        Assert.False(keys.AwaitToken.CanBeCanceled);
    }

    [Fact]
    public async Task AuthorizerTimeout_Returns50002()
    {
        using var provider = Build(new RecordingRunner(), configure: services => services.AddSingleton<Bks.Engine.Extensibility.IBksAuthorizer>(new TimingOutAuthorizer()));

        var result = await ExecuteAsync<NoteOutput>(provider, "k-r08");

        AssertFailure(result, BksErrorType.Infrastructure, 50002);
    }

    [Fact]
    public async Task EmptyConfirm_OfAValueOutput_KeepsTheExecuteOutput()
    {
        var runner = new RecordingRunner
        {
            Respond = call => RecordingRunner.Has(call, BksAction.Execute)
                ? new SptOutcome(0, "42", null, RecordingRunner.GeneratedId)
                : new SptOutcome(0, null, null, call.TransactionSeqLogId),
        };
        using var provider = Build(runner, configure: services => services
            .AddBksTransaction<NoteInput, CountEnvelope, long>(Counted, count => count
                .Envelope((seed, input) => new CountEnvelope(seed)).Executor<CountExecutor>()));

        var result = await ExecuteAsync<long>(provider, "k-r06", Counted);

        Assert.True(result.IsSuccess);
        Assert.Equal(42L, result.Value);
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

    internal sealed class RefusingRuleExecutor : BksTransactionalExecutor<NoteEnvelope, NoteOutput, NoteOutput>
    {
        public const int Code = 62901;

        protected override Task<BksResult<NoteOutput>> ApplyRuleAsync(NoteEnvelope envelope, NoteOutput validation, CancellationToken ct) =>
            Task.FromResult(BksResult<NoteOutput>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, Code, "regra recusou")));
    }

    internal sealed class CountEnvelope(BksEnvelopeSeed seed) : BksTransactionEnvelope<long>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { Text = "olá" });
    }

    internal sealed class CountExecutor : BksTransactionalExecutor<CountEnvelope, long, long>
    {
        protected override Task<BksResult<long>> ApplyRuleAsync(CountEnvelope envelope, long validation, CancellationToken ct) =>
            Task.FromResult(BksResult<long>.Success(validation));
    }

    internal sealed class TimingOutAuthorizer : Bks.Engine.Extensibility.IBksAuthorizer
    {
        public Task<BksResult<bool>> AuthorizeAsync(Bks.Engine.Sessions.BksIdentity identity, string transactionCode, BksAction action, CancellationToken ct) =>
            throw new TaskCanceledException("tempo limite do autorizador");
    }
}
