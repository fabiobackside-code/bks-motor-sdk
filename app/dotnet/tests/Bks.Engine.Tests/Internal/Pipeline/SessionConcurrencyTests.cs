using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sessions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.ExecutorTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

public sealed class SessionConcurrencyTests
{
    private const string ThrowsOnce = "NOTE.THROWS.ONCE";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task SecondCall_WhileTheFirstHoldsTheExecute_Returns40009_WithoutTouchingThePorts()
    {
        var log = new PortLog();
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var runner = new RecordingRunner { HoldExecute = release };
        using var provider = Build(runner, log: log);
        var opened = await SessionTestKit.OpenAsync(provider);
        await using var session = opened.Value!;

        var first = session.ExecuteAsync<NoteInput, NoteOutput>(Note, Hello, "k-1", Ct);
        await runner.ExecuteReached.Task.WaitAsync(Patience, Ct);
        var (catalog, keys, calls) = (log.CatalogCalls, log.KeyCalls, runner.Calls.Count);

        var second = await session.ExecuteAsync<NoteInput, NoteOutput>(Note, Hello, "k-2", Ct);

        AssertFailure(second, BksErrorType.Contract, 40009);
        Assert.Equal((catalog, keys, calls), (log.CatalogCalls, log.KeyCalls, runner.Calls.Count));
        release.SetResult();
        Assert.True((await first.WaitAsync(Patience, Ct)).IsSuccess);
    }

    [Fact]
    public async Task CallAfterASuccess_RunsNormally()
    {
        var runner = new RecordingRunner();
        using var provider = Build(runner);
        var opened = await SessionTestKit.OpenAsync(provider);
        await using var session = opened.Value!;

        var first = await session.ExecuteAsync<NoteInput, NoteOutput>(Note, Hello, "k-1", Ct);
        var second = await session.ExecuteAsync<NoteInput, NoteOutput>(Note, Hello, "k-2", Ct);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(6, runner.Calls.Count);
    }

    [Fact]
    public async Task CallAfterAnException_RunsNormally()
    {
        var runner = new RecordingRunner();
        using var provider = Build(runner, configure: services => services
            .AddSingleton<ThrowsOnceExecutor.Fuse>()
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(ThrowsOnce, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<ThrowsOnceExecutor>()));
        var opened = await SessionTestKit.OpenAsync(provider);
        await using var session = opened.Value!;

        var first = await session.ExecuteAsync<NoteInput, NoteOutput>(ThrowsOnce, Hello, "k-1", Ct);
        var second = await session.ExecuteAsync<NoteInput, NoteOutput>(ThrowsOnce, Hello, "k-2", Ct);

        AssertFailure(first, BksErrorType.Infrastructure, 50002);
        Assert.True(second.IsSuccess);
        Assert.Equal(1, runner.CountOf(BksAction.Execute));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed class ThrowsOnceExecutor(ThrowsOnceExecutor.Fuse fuse) : BksTransactionalExecutor<NoteEnvelope, NoteOutput, NoteOutput>
    {
        protected override Task<BksResult<NoteOutput>> ApplyRuleAsync(NoteEnvelope envelope, NoteOutput validation, CancellationToken ct) =>
            fuse.Blow()
                ? throw new InvalidOperationException("primeira chamada")
                : Task.FromResult(BksResult<NoteOutput>.Success(validation));

        internal sealed class Fuse
        {
            private int _blown;

            public bool Blow() => Interlocked.Exchange(ref _blown, 1) == 0;
        }
    }
}
