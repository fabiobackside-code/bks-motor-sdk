using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.ExecutorTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

public sealed class CatalogSwitchTests
{
    private const string Refusing = "NOTE.REFUSING";
    private const string Counted = "NOTE.COUNTED";

    [Theory]
    [InlineData(true, new[] { 1, 18, 20 })]
    [InlineData(false, new[] { 1, 2, 4 })]
    public async Task WritesLog_TurnsTheRegisterBit(bool writesLog, int[] masks)
    {
        var runner = new RecordingRunner();
        using var provider = Build(runner, NoteRow(writesLog, usesIdempotency: false));

        var result = await ExecuteAsync<NoteOutput>(provider, null);

        Assert.True(result.IsSuccess);
        Assert.Equal(masks, runner.Masks);
    }

    [Theory]
    [InlineData(true, 24)]
    [InlineData(false, 8)]
    public async Task WritesLog_TurnsTheRegisterBitOfTheCancel(bool writesLog, int cancel)
    {
        var runner = new RecordingRunner();
        using var provider = Build(runner, NoteRow(writesLog, usesIdempotency: false), configure: services => services
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Refusing, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<RefusingExecuteExecutor>()));

        await ExecuteAsync<NoteOutput>(provider, null, Refusing);

        var masks = runner.Masks.ToList();
        var execute = masks.IndexOf(writesLog ? 18 : 2);
        Assert.True(execute >= 0);
        Assert.Contains(cancel, masks.GetRange(execute + 1, masks.Count - execute - 1));
        Assert.All(runner.Calls, call =>
        {
            if (RecordingRunner.Has(call, BksAction.Validate))
            {
                Assert.Equal(1, call.Action);
            }
        });
    }

    [Fact]
    public async Task UsesIdempotency_ReadsAndRequestsTheKey_BeforeTheValidate()
    {
        var flow = new FlowLog();
        var runner = new RecordingRunner(flow);
        using var provider = Build(runner, NoteRow(writesLog: true, usesIdempotency: true), new RecordingKeyStore(flow));

        await ExecuteAsync<NoteOutput>(provider, "k-59");
        await ExecuteAsync<NoteOutput>(provider, "k-59");

        Assert.Equal(new[] { "key-read:k-59", "key-request:k-59", "spt:1" }, flow.Events.Take(3));
    }

    [Fact]
    public async Task WithoutIdempotency_TheKeyPortIsNotCalled()
    {
        var flow = new FlowLog();
        var keys = new RecordingKeyStore(flow);
        var runner = new RecordingRunner(flow);
        using var provider = Build(runner, NoteRow(writesLog: true, usesIdempotency: false), keys);

        var first = await ExecuteAsync<NoteOutput>(provider, "k-59");
        var second = await ExecuteAsync<NoteOutput>(provider, "k-59");

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(0, keys.Calls);
        Assert.Equal(6, runner.Calls.Count);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("k-60")]
    public async Task KeyOfACodeWithoutIdempotency_ReachesNeitherTheContextNorTheRunner(string? key)
    {
        var contexts = new List<BksTransactionContext>();
        var keys = new RecordingKeyStore(new FlowLog());
        var runner = new RecordingRunner();
        using var provider = Build(runner, ReadRow(), keys, configure: services => services
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Counted, note => note
                .Envelope((seed, input) =>
                {
                    contexts.Add(seed.Context);
                    return new NoteEnvelope(seed, input);
                })
                .Executor<NoteExecutor>()));

        var result = await ExecuteAsync<NoteOutput>(provider, key, Counted);

        Assert.True(result.IsSuccess);
        Assert.Null(Assert.Single(contexts).IdempotencyKey);
        Assert.Equal(3, runner.Calls.Count);
        Assert.All(runner.Calls, call => Assert.Null(call.Context.IdempotencyKey));
        Assert.Equal(0, keys.Calls);
    }

    [Theory]
    [InlineData(true, new string[] { })]
    [InlineData(false, new[] { "rule" })]
    public async Task RuleInSpt_SkipsTheApplyRule_AndTellsTheSpt(bool ruleInSpt, string[] rule)
    {
        var flow = new FlowLog();
        var runner = new RecordingRunner(flow);
        using var provider = Build(runner, NoteRow(ruleInSpt: ruleInSpt), configure: services => services
            .AddSingleton(flow)
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Counted, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<CountingRuleExecutor>()));

        var result = await ExecuteAsync<NoteOutput>(provider, "k-1", Counted);

        Assert.True(result.IsSuccess);
        Assert.Equal(new[] { "spt:1" }.Concat(rule).Concat(["spt:18", "spt:20"]), flow.Events);
        Assert.All(runner.Calls, call => AssertRuleContext(call, ruleInSpt));
    }

    internal sealed class RefusingExecuteExecutor : BksTransactionalExecutor<NoteEnvelope, NoteOutput, NoteOutput>
    {
        protected override Task<BksResult<NoteOutput>> ApplyRuleAsync(NoteEnvelope envelope, NoteOutput validation, CancellationToken ct) =>
            Task.FromResult(BksResult<NoteOutput>.Success(validation));

        protected override async Task<BksResult<NoteOutput>> ExecuteAsync(NoteEnvelope envelope, BksSptCall<NoteOutput> persist, CancellationToken ct)
        {
            await persist(ct);
            return BksResult<NoteOutput>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, 62903, "recusa da ação"));
        }
    }

    internal sealed class CountingRuleExecutor(FlowLog flow) : BksTransactionalExecutor<NoteEnvelope, NoteOutput, NoteOutput>
    {
        protected override Task<BksResult<NoteOutput>> ApplyRuleAsync(NoteEnvelope envelope, NoteOutput validation, CancellationToken ct)
        {
            flow.Add("rule");
            return Task.FromResult(BksResult<NoteOutput>.Success(validation));
        }
    }
}
