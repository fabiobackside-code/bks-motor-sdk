using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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
        Assert.False(runner.Calls.Last(call => call.Action == 24).Cancelled);
    }

    [Fact]
    public async Task TimeoutInTheConfirm_Returns50104_WithoutCompensating_AndLeavesTheKeyAt1()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-56", SleepConfirm);

        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, 50104);
        Assert.NotNull(result.TransactionId);
        Assert.Equal("P,-", await LogStateAsync(database, result.TransactionId));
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
    public async Task ResendAfterTheConfirmTimeout_Returns40008_AndTheKeyStaysAt1()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        await NoteAsync(engine, "olá", "k-e9", SleepConfirm);

        var result = await NoteAsync(engine, "olá", "k-e9", SleepConfirm);

        PipelineTestKit.AssertFailure(result, BksErrorType.Contract, 40008);
        Assert.Equal("1,", await KeyStateAsync(database, "k-e9"));
    }

    private sealed record ObservedCall(int Action, bool Cancelled);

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
                _calls.Add(new ObservedCall(call.Action, ct.IsCancellationRequested));
            }

            if (RecordingRunner.Has(call, BksAction.Execute))
            {
                await cancellation.CancelAsync();
            }

            return BksResult<SptOutcome>.Success(RecordingRunner.Ok(call));
        }
    }
}
