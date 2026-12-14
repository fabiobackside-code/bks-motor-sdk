using System;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Tests.Internal.Pipeline;
using Bks.Engine.Tests.Sql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.RecoveryTestKit;

namespace Bks.Engine.Tests.Diagnostics;

[Collection(PostgreSqlCollection.Name)]
public sealed class EngineMetricsTests(PostgreSqlFixture fixture)
{
    private const string NoteSpt = "bks_sample.spt_sample_note";

    private readonly EndToEndTestKit _kit = new(fixture);
    private readonly PostProcessingScript _script = new();

    [Theory]
    [MemberData(nameof(OperationSpanTests.Operations), MemberType = typeof(OperationSpanTests))]
    public async Task TransactionDuration_MeasuresSuccessAndRefusal_WithTheOperation(string operation)
    {
        await using var database = await OperationSpanTests.DatabaseAsync(_kit);
        using var engine = OperationSpanTests.Engine(_kit, database, _script);
        var success = await OperationSpanTests.PrepareAsync(database, engine, operation, refuse: false);
        var refusal = await OperationSpanTests.PrepareAsync(database, engine, operation, refuse: true);
        using var metrics = new MetricCapture();

        await success();
        var (errors, _) = await refusal();

        var measured = metrics.Of(BksDiagnostics.TransactionDurationName);
        Assert.Equal(["Success", "Failure"], measured.Select(item => item.Tags[BksDiagnostics.OutcomeTag]));
        Assert.All(measured, item =>
        {
            Assert.Equal(operation == "recover_by_key" ? "recover" : operation, item.Tags[BksDiagnostics.OperationTag]);
            Assert.Equal(operation == "reverse" ? ValidationStepTests.ValidatedReversal : ValidationStepTests.Validated, item.Tags[BksDiagnostics.TransactionCodeTag]);
            Assert.Equal("wallet", item.Tags[BksDiagnostics.ChannelTag]);
            Assert.True(item.Value >= 0);
        });
        Assert.False(measured[0].Tags.ContainsKey(BksDiagnostics.ErrorTypeTag));
        Assert.Equal(errors[0].Type.ToString(), measured[1].Tags[BksDiagnostics.ErrorTypeTag]);
        metrics.AssertClosedAttributes();
    }

    [Fact]
    public async Task TransactionDuration_OfAnUnregisteredCode_MeasuresAFixedValue()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        using var metrics = new MetricCapture();

        var result = await NoteAsync(engine, "olá", "m-unreg", "TEST.ARBITRARY.CODE.4711");

        Assert.False(result.IsSuccess);
        var measured = Assert.Single(metrics.Of(BksDiagnostics.TransactionDurationName));
        Assert.Equal(BksDiagnostics.TransactionCodeUnregistered, measured.Tags[BksDiagnostics.TransactionCodeTag]);
        Assert.Equal("unregistered", BksDiagnostics.TransactionCodeUnregistered);
    }

    [Fact]
    public async Task TransactionDuration_OfACancelledCall_IsAFailure_AndTheSpanIsAnError()
    {
        await using var database = await AutomaticReversalTests.DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        using var call = new CancellationTokenSource();
        _script.Behavior = PostBehavior.CancelsToken;
        _script.Cancellation = call;
        using var spans = new RecoverySpans();
        using var metrics = new MetricCapture();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => NoteAsync(engine, "olá", "m-b6", AutomaticReversalTests.Critical, call.Token));

        var measured = Assert.Single(metrics.Of(BksDiagnostics.TransactionDurationName));
        Assert.Equal("Failure", measured.Tags[BksDiagnostics.OutcomeTag]);
        var execute = Assert.Single(spans.Own, span => span.OperationName == BksDiagnostics.TransactionExecuteSpanName);
        Assert.Equal(ActivityStatusCode.Error, execute.Status);
        metrics.AssertClosedAttributes();
    }

    [Fact]
    public async Task SptDuration_IsMeasuredPerCall_ByTheDatabaseConvention()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        using var metrics = new MetricCapture();

        var result = await NoteAsync(engine, "olá", "m-13");

        Assert.True(result.IsSuccess, Errors(result));
        var calls = metrics.Of(BksDiagnostics.DbClientOperationDurationName);
        Assert.Equal(["Validate", "Execute", "Confirm"], calls.Select(item => item.Tags[BksDiagnostics.TransactionActionTag]));
        Assert.All(calls, item =>
        {
            Assert.Equal("postgresql", item.Tags[BksDiagnostics.DbSystemNameTag]);
            Assert.Equal("CALL", item.Tags[BksDiagnostics.DbOperationNameTag]);
            Assert.Equal(NoteSpt, item.Tags[BksDiagnostics.DbStoredProcedureNameTag]);
            Assert.False(item.Tags.ContainsKey(BksDiagnostics.ErrorTypeTag));
        });
        Assert.DoesNotContain(metrics.Own, item => item.Instrument == "bks.spt.duration");
        metrics.AssertClosedAttributes();
    }

    [Fact]
    public async Task SptDuration_MeasuresTheCancelOfTheCompensation()
    {
        await using var database = await AutomaticReversalTests.DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        using var metrics = new MetricCapture();

        await NoteAsync(engine, "olá", "m-13c", AutomaticReversalTests.CriticalAfterFailure);

        Assert.Contains(metrics.Of(BksDiagnostics.DbClientOperationDurationName), item => Equals(item.Tags[BksDiagnostics.TransactionActionTag], "Cancel"));
    }

    [Fact]
    public async Task SptDuration_OfARefusedCall_CarriesTheErrorType()
    {
        await using var database = await ValidationStepTests.DatabaseAsync(_kit);
        using var engine = ValidationStepTests.Engine(_kit, database);
        using var metrics = new MetricCapture();

        var result = await NoteAsync(engine, "", "m-13r", ValidationStepTests.Validated);

        Assert.False(result.IsSuccess);
        var validate = Assert.Single(metrics.Of(BksDiagnostics.DbClientOperationDurationName));
        Assert.Equal(result.Errors[0].Type.ToString(), validate.Tags[BksDiagnostics.ErrorTypeTag]);
        metrics.AssertClosedAttributes();
    }

    [Theory]
    [InlineData("new", "registered")]
    [InlineData("replay", "replayed")]
    [InlineData("in_progress", "in_progress")]
    [InlineData("other_code", "key_conflict")]
    public async Task KeyOutcome_IsCountedOnce_WithTheText(string kind, string outcome)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var key = $"m-14-{kind}";
        switch (kind)
        {
            case "replay":
                Assert.True((await NoteAsync(engine, "olá", key)).IsSuccess);
                break;
            case "in_progress":
                await OpenKeyAsync(database, key);
                break;
            case "other_code":
                await OpenKeyAsync(database, key, "TEST.OTHER.CODE");
                break;
        }

        using var metrics = new MetricCapture();

        await NoteAsync(engine, "olá", key);

        var counted = Assert.Single(metrics.Of(BksDiagnostics.IdempotencyOutcomesName));
        Assert.Equal((1d, outcome), (counted.Value, counted.Tags[BksDiagnostics.IdempotencyOutcomeTag]));
        Assert.Single(counted.Tags);
        metrics.AssertClosedAttributes();
    }

    [Fact]
    public async Task AutomaticReversals_AreCounted_WithTheCodeAndTheOutcome()
    {
        await using var database = await AutomaticReversalTests.DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        _script.Behavior = PostBehavior.Refuses;
        using var metrics = new MetricCapture();

        await NoteAsync(engine, "olá", "m-16a", AutomaticReversalTests.Critical);
        await NoteAsync(engine, "olá", "m-16b", AutomaticReversalTests.CancelRefused);
        await NoteAsync(engine, "olá", "m-16c", AutomaticReversalTests.CriticalAfterFailure);

        var counted = metrics.Of(BksDiagnostics.PostProcessingReversalsName);
        Assert.Equal(
            [(AutomaticReversalTests.Critical, "Success"), (AutomaticReversalTests.CancelRefused, "Failure")],
            counted.Select(item => ((string?)item.Tags[BksDiagnostics.TransactionCodeTag], (string?)item.Tags[BksDiagnostics.OutcomeTag])));
        Assert.All(counted, item => Assert.Equal(1d, item.Value));
        metrics.AssertClosedAttributes();
    }
}
