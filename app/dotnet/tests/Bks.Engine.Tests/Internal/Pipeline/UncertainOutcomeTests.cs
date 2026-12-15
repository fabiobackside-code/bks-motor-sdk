using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class UncertainOutcomeTests(PostgreSqlFixture fixture)
{
    private const string Dropped = "bks-e7";

    private readonly EndToEndTestKit _kit = new(fixture);

    [Fact]
    public async Task CancellationBetweenExecuteAndConfirm_CompensatesWithALiveToken_ThenPropagates()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        var runner = new CancellingRunner(cancellation);
        using var provider = ExecutorTestKit.Build(new RecordingRunner(), PipelineTestKit.NoteRow(usesIdempotency: false),
            configure: services => services.AddSingleton<ISptRunner>(runner));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            PipelineTestKit.ExecuteAsync<PipelineTestKit.NoteOutput>(provider, null, ct: cancellation.Token));

        AssertCancelAfterExecute(runner.Calls.Select(call => call.Action).ToList(), 18, 24);
        var cancel = runner.Calls.Last(call => call.Action == 24);
        Assert.False(cancel.Cancelled);
        var cause = JsonNode.Parse(cancel.Payload)!["error"]!;
        Assert.Equal(("Infrastructure", BksErrorCodes.CallCancelledBeforeConfirm), (cause["type"]!.GetValue<string>(), cause["code"]!.GetValue<int>()));
    }

    [Fact]
    public async Task ExceptionAfterTheCommittedConfirm_DoesNotCompensate()
    {
        var runner = new RecordingRunner();
        using var provider = ExecutorTestKit.Build(runner, configure: services => services
            .AddBksTransaction<PipelineTestKit.NoteInput, PipelineTestKit.NoteEnvelope, PipelineTestKit.NoteOutput>(ThrowsAfterConfirm, note => note
                .Envelope((seed, input) => new PipelineTestKit.NoteEnvelope(seed, input)).Executor<ThrowingAfterConfirm>()));

        await PipelineTestKit.ExecuteAsync<PipelineTestKit.NoteOutput>(provider, "k-68", ThrowsAfterConfirm);

        Assert.Equal(1, runner.CountOf(BksAction.Confirm));
        Assert.DoesNotContain(runner.Masks, mask => mask is 24 or 8);
    }

    [Fact]
    public async Task TimeoutInTheConfirm_Returns50104_WithoutCompensating_AndLeavesTheKeyAt1()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-56", SleepConfirm);

        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, 50104);
        Assert.NotNull(result.TransactionSeqLogId);
        Assert.Equal("P,-", await LogStateAsync(database, result.TransactionSeqLogId));
        Assert.DoesNotContain(24, _kit.Calls.Masks);
        Assert.Equal("1,", await KeyStateAsync(database, "k-56"));
    }

    [Fact]
    public async Task ConnectionDroppedAfterTheExecute_Returns50105Then50204()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database, Dropped);
        _kit.Calls.AfterSpt = async call =>
        {
            if (call.Action == 18)
            {
                await SqlTestKit.ExecuteAsync(database,
                    $"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE application_name = '{Dropped}'");
            }
        };

        var result = await NoteAsync(engine, "olá", "k-e7");

        Assert.True(result.Errors.Count >= 2, Errors(result));
        Assert.Equal(50105, result.Errors[0].Code);
        Assert.Equal(50204, result.Errors[1].Code);
    }

    [Fact]
    public async Task ResendAfterTheConfirmTimeout_Returns40010_AndTheKeyStaysAt1()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await NoteAsync(engine, "olá", "k-e9", SleepConfirm);

        var result = await NoteAsync(engine, "olá", "k-e9", SleepConfirm);

        PipelineTestKit.AssertFailure(result, BksErrorType.Contract, BksErrorCodes.ExecutionInProgress);
        Assert.Equal("1,", await KeyStateAsync(database, "k-e9"));
    }

    private const string ThrowsAfterConfirm = "TEST.CONFIRM.THROWS.AFTER";

    private sealed record ObservedCall(int Action, bool Cancelled, string Payload);

    private sealed class ThrowingAfterConfirm
        : BksTransactionalExecutor<PipelineTestKit.NoteEnvelope, PipelineTestKit.NoteOutput, PipelineTestKit.NoteOutput>
    {
        protected override Task<BksResult<PipelineTestKit.NoteOutput>> ApplyRuleAsync(
            PipelineTestKit.NoteEnvelope envelope, PipelineTestKit.NoteOutput validation, CancellationToken ct) =>
            Task.FromResult(BksResult<PipelineTestKit.NoteOutput>.Success(validation));

        protected override async Task<BksResult<PipelineTestKit.NoteOutput>> ConfirmAsync(
            PipelineTestKit.NoteEnvelope envelope, PipelineTestKit.NoteOutput output,
            BksSptCall<PipelineTestKit.NoteOutput> persist, CancellationToken ct)
        {
            await persist(ct);
            throw new InvalidOperationException("falha do executor depois da spt do Confirm");
        }
    }

    private sealed class CancellingRunner(CancellationTokenSource cancellation) : ISptRunner
    {
        private readonly List<ObservedCall> _calls = [];

        public IReadOnlyList<ObservedCall> Calls
        {
            get
            {
                lock (_calls)
                {
                    return [.. _calls];
                }
            }
        }

        public async Task<BksResult<SptOutcome>> RunAsync(SptCall call, CancellationToken ct)
        {
            lock (_calls)
            {
                _calls.Add(new ObservedCall(call.Action, ct.IsCancellationRequested, call.PayloadJson));
            }

            if (RecordingRunner.Has(call, BksAction.Execute))
            {
                await cancellation.CancelAsync();
            }

            return BksResult<SptOutcome>.Success(RecordingRunner.Ok(call));
        }
    }
}
