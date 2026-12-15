using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sessions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class ValidationStepTests(PostgreSqlFixture fixture)
{
    public const string Validated = "TEST.VALIDATED.NOTE";
    public const string ValidatedReversal = "TEST.VALIDATED.REVERSAL";

    private readonly EndToEndTestKit _kit = new(fixture);

    public static TheoryData<string> Routes => new() { "Execute", "Pending", "Reverse" };

    [Theory]
    [MemberData(nameof(Routes))]
    public async Task Refusal_ReturnsOnlyTheValidationError_BeforeTheSpt_AndWritesNothing(string route)
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = Engine(_kit, database);
        var original = route == "Reverse" ? await ConfirmedAsync(engine, "o-01") : 0;
        var before = await SnapshotAsync(database);
        _kit.Calls.Clear();

        var refused = await RouteAsync(engine, route, "invalido", "v-01", original);

        var error = Assert.Single(refused.Errors);
        Assert.Equal((TextValidation.RefusalCode, BksErrorOrigin.Application), (error.Code, error.Origin));
        Assert.Empty(_kit.Calls.Spt);
        Assert.Equal(before, await SnapshotAsync(database));

        var accepted = await RouteAsync(engine, route, "ok", "v-02", original);

        Assert.True(accepted.IsSuccess, Errors(accepted));
    }

    [Fact]
    public async Task ThrowingValidation_Returns50002_MarksStep10_AndCallsNoSpt()
    {
        await using var database = await DatabaseAsync(_kit);
        using var engine = Engine(_kit, database);
        using var spans = new SpanCapture();
        using var test = new Activity("test-02").Start();

        var result = await NoteAsync(engine, "lanca", "v-03", Validated);

        Assert.Single(result.Errors, error => error.Code == BksErrorCodes.UnexpectedExecutionFailure);
        Assert.Empty(_kit.Calls.Spt);
        Assert.Contains(spans.Stopped.ToList(), span =>
            span.TraceId == test.TraceId && span.OperationName == "step.10" && span.Status == ActivityStatusCode.Error);
    }

    /// <summary>Uma base com a nota validada e o estorno validado dela no catálogo.</summary>
    internal static async Task<NpgsqlConnection> DatabaseAsync(EndToEndTestKit kit)
    {
        var database = await kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, Validated);
        await WriteCatalogAsync(database, ValidatedReversal, "bks_sample.spt_sample_note_reversal");
        return database;
    }

    /// <summary>O motor com a nota validada, o estorno validado dela e o que mais o teste registrar.</summary>
    internal static ServiceProvider Engine(EndToEndTestKit kit, NpgsqlConnection database, System.Action<IServiceCollection>? configure = null) =>
        kit.Engine(database, configure: services =>
        {
            services.AddBksTransaction<NoteText, NoteEnvelope, Created>(Validated, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<ApprovingNote>().Validation<TextValidation>());
            services.AddBksTransaction<NoteText, ReversalNoteEnvelope, Created>(ValidatedReversal, note => note
                .Envelope((seed, input) => new ReversalNoteEnvelope(seed, input)).Executor<ApprovingReversal>()
                .Validation<TextValidation>().Reverses(Validated));
            configure?.Invoke(services);
        });

    private static async Task<long> ConfirmedAsync(ServiceProvider engine, string key)
    {
        var confirmed = await NoteAsync(engine, "ok", key, Validated);
        Assert.True(confirmed.IsSuccess, Errors(confirmed));
        return confirmed.TransactionSeqLogId!.Value;
    }

    private static async Task<BksResult<Created>> RouteAsync(ServiceProvider engine, string route, string text, string key, long original)
    {
        var opened = await SessionTestKit.OpenAsync(engine);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        var ct = TestContext.Current.CancellationToken;
        return route switch
        {
            "Execute" => await session.ExecuteAsync<NoteText, Created>(Validated, new NoteText(text), key, ct),
            "Pending" => await session.ExecutePendingAsync<NoteText, Created>(Validated, new NoteText(text), key, ct),
            _ => await session.ReverseAsync<NoteText, Created>(
                ValidatedReversal, new BksTransactionKey(original, Validated), new NoteText(text), key, ct),
        };
    }
}
