using System;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Internal.Pipeline;
using Bks.Engine.Tests.Sql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.RecoveryTestKit;

namespace Bks.Engine.Tests.Diagnostics;

[Collection(PostgreSqlCollection.Name)]
public sealed class DatabaseSpanTests(PostgreSqlFixture fixture)
{
    private const string NoteSpt = "bks_sample.spt_sample_note";

    private readonly EndToEndTestKit _kit = new(fixture);
    private readonly PostProcessingScript _script = new();

    [Fact]
    public async Task EachSptCall_FollowsTheDatabaseConvention_InTheOrderOfTheActions()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        using var spans = new RecoverySpans();

        var result = await NoteAsync(engine, "olá", "db-07");

        Assert.True(result.IsSuccess, Errors(result));
        var calls = spans.Own.Where(span => span.OperationName.StartsWith(BksDiagnostics.SptSpanPrefix, StringComparison.Ordinal))
            .OrderBy(span => span.StartTimeUtc).ToList();
        Assert.Equal(["Validate", "Execute", "Confirm"], calls.Select(span => span.GetTagItem(BksDiagnostics.TransactionActionTag)));
        Assert.All(calls, span =>
        {
            Assert.Equal($"CALL {NoteSpt}", span.OperationName);
            Assert.Equal("postgresql", span.GetTagItem(BksDiagnostics.DbSystemNameTag));
            Assert.Equal("CALL", span.GetTagItem(BksDiagnostics.DbOperationNameTag));
            Assert.Equal(NoteSpt, span.GetTagItem(BksDiagnostics.DbStoredProcedureNameTag));
            Assert.Null(span.GetTagItem("bks.procedure"));
        });
        Assert.DoesNotContain(spans.Own, span => span.OperationName == "bks.spt.exec");
    }

    [Fact]
    public async Task CancelOfTheCompensation_HasItsOwnCallSpan()
    {
        await using var database = await AutomaticReversalTests.DatabaseAsync(_kit);
        using var engine = AutomaticReversalTests.Engine(_kit, database, _script);
        using var spans = new RecoverySpans();

        var result = await NoteAsync(engine, "olá", "db-07c", AutomaticReversalTests.CriticalAfterFailure);

        Assert.False(result.IsSuccess);
        Assert.Contains(spans.Own, span => span.OperationName == $"CALL {NoteSpt}"
            && Equals(span.GetTagItem(BksDiagnostics.TransactionActionTag), nameof(BksAction.Cancel)));
    }

    [Theory]
    [InlineData("new", "registered")]
    [InlineData("replay", "replayed")]
    [InlineData("in_progress", "in_progress")]
    [InlineData("other_code", "key_conflict")]
    public async Task KeyCheck_CarriesTheOutcomeAsText(string kind, string outcome)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);
        var key = $"db-14-{kind}";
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

        using var spans = new RecoverySpans();

        await NoteAsync(engine, "olá", key);

        var check = Assert.Single(spans.Own, span => span.OperationName == BksDiagnostics.IdempotencyCheckSpanName);
        Assert.Equal(outcome, check.GetTagItem(BksDiagnostics.IdempotencyOutcomeTag));
        Assert.Equal(
            (BksDiagnostics.IdempotencyOutcomeRegistered, BksDiagnostics.IdempotencyOutcomeReplayed,
                BksDiagnostics.IdempotencyOutcomeInProgress, BksDiagnostics.IdempotencyOutcomeKeyConflict),
            ("registered", "replayed", "in_progress", "key_conflict"));
    }
}
