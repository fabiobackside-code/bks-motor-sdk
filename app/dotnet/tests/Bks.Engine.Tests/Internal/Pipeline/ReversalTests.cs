using System;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sessions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.DecisionTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.RecoveryTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class ReversalTests(PostgreSqlFixture fixture)
{
    private const string NoKeyReversal = "SAMPLE.NOTE.NOKEY.REVERSAL";
    private const string ReversalSpt = "bks_sample.spt_sample_note_reversal";

    private readonly EndToEndTestKit _kit = new(fixture);
    private readonly ReversalSwitch _gate = new();

    [Fact]
    public async Task ConfirmedNote_IsReversed_TheOriginalIsMarked_AndTheContextCarriesTheOriginal()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteReversalCatalogAsync(database);
        using var engine = _kit.Engine(database, configure: Register);
        var id = await ConfirmedNoteAsync(engine, "n-14");
        _kit.Calls.Clear();
        var result = await ReverseAsync(engine, Reversal, new BksTransactionKey(id, Note), "r-14");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.NotNull(result.TransactionSeqLogId);
        var rid = result.TransactionSeqLogId!.Value;
        Assert.Equal("C,-", await LogStateAsync(database, rid));
        Assert.Equal(id, await SqlTestKit.ScalarAsync<long>(database, $"SELECT reversal_of FROM bks.business_log WHERE transaction_id = {rid}"));
        Assert.Equal("C,R", await LogStateAsync(database, id));
        Assert.Equal(rid, await SqlTestKit.ScalarAsync<long>(database, $"SELECT reversal_transaction_id FROM bks.business_log WHERE transaction_id = {id}"));
        var execute = Assert.Single(_kit.Calls.Spt, call => (call.Action & (int)BksAction.Execute) != 0);
        Assert.Equal(id, ReversalOfIn(execute));
        Assert.All(_kit.Calls.Spt, call => Assert.Equal(id, ReversalOfIn(call)));
        var seed = _gate.Seed!.Value;
        Assert.Equal(id, seed.Context.ReversalOf);
        Assert.Equal(BksExecutionMode.Reverse, seed.Context.Mode);
    }

    [Theory]
    [InlineData("missing", BksErrorCodes.ReversalOriginalNotFound)]
    [InlineData("other-tenant", BksErrorCodes.ReversalOriginalNotFound)]
    [InlineData("other-code", BksErrorCodes.ReversalOriginalNotFound)]
    [InlineData("reversal", BksErrorCodes.ReversalOriginalIsReversal)]
    [InlineData("pending", BksErrorCodes.ReversalOriginalNotConfirmed)]
    [InlineData("reversed", BksErrorCodes.ReversalOriginalAlreadyReversed)]
    public async Task RefusedOriginal_FailsBeforeTheSpt_WithoutWritingTheKey(string kind, int code)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteReversalCatalogAsync(database);
        using var engine = _kit.Engine(database, configure: Register);
        var original = await PrepareOriginalAsync(database, engine, kind);
        var before = await SnapshotAsync(database);
        _kit.Calls.Clear();
        using var spans = new RecoverySpans();

        var result = await ReverseAsync(engine, Reversal, original, "r-15");

        var error = Assert.Single(result.Errors);
        Assert.Equal(code, error.Code);
        Assert.Equal(BksErrorType.Business, error.Type);
        Assert.Equal(BksErrorOrigin.Engine, error.Origin);
        Assert.Empty(_kit.Calls.Spt);
        Assert.DoesNotContain(spans.Own, span => span.OperationName.StartsWith(BksDiagnostics.SptSpanPrefix, StringComparison.Ordinal));
        Assert.Equal("none", await KeyStateAsync(database, "r-15"));
        Assert.Equal(before, await SnapshotAsync(database));
    }

    [Theory]
    [InlineData("execute", BksErrorCodes.ReversalRouteMismatch)]
    [InlineData("pending", BksErrorCodes.ReversalRouteMismatch)]
    [InlineData("no-link", BksErrorCodes.ReversalRouteMismatch)]
    [InlineData("other-code", BksErrorCodes.ReversalOfOtherCode)]
    public async Task RouteAndLink_AreRefused_AsContract_WithoutCallingTheSpt(string kind, int code)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteReversalCatalogAsync(database);
        using var engine = _kit.Engine(database, configure: Register);
        var id = await ConfirmedNoteAsync(engine, "n-16");
        _kit.Calls.Clear();
        var before = await SnapshotAsync(database);

        var result = kind switch
        {
            "execute" => await NoteAsync(engine, "olá", "r-16", Reversal),
            "pending" => await PendingAsync(engine, "olá", "r-16", Reversal),
            "no-link" => await ReverseAsync(engine, Note, new BksTransactionKey(id, Note), "r-16"),
            _ => await ReverseAsync(engine, Reversal, new BksTransactionKey(999_999, OtherCode), "r-16"),
        };

        var error = Assert.Single(result.Errors, item => item.Code == code);
        Assert.Equal(BksErrorType.Contract, error.Type);
        Assert.Empty(_kit.Calls.Spt);
        Assert.Equal(before, await SnapshotAsync(database));
    }

    [Fact]
    public async Task ReversalThatFailsAfterTheExecute_IsCompensated_AndTheOriginalCanBeReversedAgain()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteReversalCatalogAsync(database);
        _gate.Fails = true;
        using var engine = _kit.Engine(database, configure: Register);
        var id = await ConfirmedNoteAsync(engine, "n-18");
        var original = new BksTransactionKey(id, Note);

        var failed = await ReverseAsync(engine, Reversal, original, "r-18a");

        Assert.Contains(failed.Errors, error => error.Code == 62903);
        Assert.NotNull(failed.TransactionSeqLogId);
        Assert.Equal("P,R", await LogStateAsync(database, failed.TransactionSeqLogId));
        Assert.Equal("C,-", await LogStateAsync(database, id));
        Assert.Equal(string.Empty, await SqlTestKit.ScalarAsync<string>(database,
            $"SELECT coalesce(reversal_transaction_id::text, '') FROM bks.business_log WHERE transaction_id = {id}"));

        _gate.Fails = false;
        var reversed = await ReverseAsync(engine, Reversal, original, "r-18b");

        Assert.True(reversed.IsSuccess, Errors(reversed));
        Assert.Equal(reversed.TransactionSeqLogId, await SqlTestKit.ScalarAsync<long>(database,
            $"SELECT reversal_transaction_id FROM bks.business_log WHERE transaction_id = {id}"));
        var third = await ReverseAsync(engine, Reversal, original, "r-18c");
        Assert.Contains(third.Errors, error => error.Code == BksErrorCodes.ReversalOriginalAlreadyReversed);
    }

    [Fact]
    public async Task NoteWithoutKey_IsReversedByItsNumber()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, NoKeyReversal, ReversalSpt, usesIdempotency: false);
        using var engine = _kit.Engine(database, configure: services => Register(services, NoKeyReversal, NoKey));
        var created = await NoteAsync(engine, "olá", null, NoKey);
        Assert.True(created.IsSuccess, Errors(created));
        var id = created.Value!.TransactionSeqLogId;

        var result = await ReverseAsync(engine, NoKeyReversal, new BksTransactionKey(id, NoKey), null);

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal("C,R", await LogStateAsync(database, id));
        Assert.Equal(result.TransactionSeqLogId, await SqlTestKit.ScalarAsync<long>(database,
            $"SELECT reversal_transaction_id FROM bks.business_log WHERE transaction_id = {id}"));
    }

    [Fact]
    public async Task OriginalReversedBetweenTheCheckAndTheSpt_IsRefusedByTheSpt_WithoutALine()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteReversalCatalogAsync(database);
        using var engine = _kit.Engine(database, configure: Register);
        var id = await ConfirmedNoteAsync(engine, "n-20");
        _kit.Calls.Clear();
        _kit.Calls.BeforeSpt = async call =>
        {
            if ((call.Action & (int)BksAction.Execute) != 0)
            {
                await MarkReversedAsync(database, id);
            }
        };

        var result = await ReverseAsync(engine, Reversal, new BksTransactionKey(id, Note), "r-20");

        var error = Assert.Single(result.Errors, item => item.Code == BksErrorCodes.ReversalOriginalAlreadyReversed);
        Assert.Equal(BksErrorType.Business, error.Type);
        Assert.Equal(BksErrorOrigin.SqlBusiness, error.Origin);
        Assert.NotEmpty(_kit.Calls.Spt);
        Assert.Equal(0L, await CountAsync(database, "bks.business_log", $"reversal_of = {id}"));
    }

    [Fact]
    public async Task ResendOfTheKeyOfAConcludedReversal_ReturnsTheFirstAnswer_WithoutCheckingTheOriginalAgain()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteReversalCatalogAsync(database);
        using var engine = _kit.Engine(database, configure: Register);
        var id = await ConfirmedNoteAsync(engine, "n-e5");
        var original = new BksTransactionKey(id, Note);
        var first = await ReverseAsync(engine, Reversal, original, "r-e5");
        Assert.True(first.IsSuccess, Errors(first));
        var before = await SnapshotAsync(database);
        _kit.Calls.Clear();

        var resend = await ReverseAsync(engine, Reversal, original, "r-e5");

        Assert.True(resend.IsSuccess, Errors(resend));
        Assert.Equal(first.TransactionSeqLogId, resend.TransactionSeqLogId);
        Assert.Empty(_kit.Calls.Spt);
        Assert.Equal(before, await SnapshotAsync(database));
    }

    [Fact]
    public async Task ReversalWhoseExecutorThrowsAfterTheExecute_IsCompensated_With50002()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteReversalCatalogAsync(database);
        _gate.Throws = true;
        using var engine = _kit.Engine(database, configure: Register);
        var id = await ConfirmedNoteAsync(engine, "n-e6");
        _kit.Calls.Clear();

        var result = await ReverseAsync(engine, Reversal, new BksTransactionKey(id, Note), "r-e6");

        AssertCancelAfterExecute(_kit.Calls.Masks, 18, 24);
        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, BksErrorCodes.UnexpectedExecutionFailure);
        Assert.Equal("C,-", await LogStateAsync(database, id));
        Assert.Equal("P,R", await LogStateAsync(database, result.TransactionSeqLogId));
    }

    [Fact]
    public async Task TheReversalItself_IsRecoveredAsConfirmed_AndCannotBeReversed()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteReversalCatalogAsync(database);
        using var engine = _kit.Engine(database, configure: Register);
        var id = await ConfirmedNoteAsync(engine, "n-e2");
        var reversed = await ReverseAsync(engine, Reversal, new BksTransactionKey(id, Note), "r-e2");
        Assert.True(reversed.IsSuccess, Errors(reversed));
        var rid = reversed.TransactionSeqLogId!.Value;

        var state = Succeeded(await RecoverAsync(engine, rid, Reversal));
        var again = await ReverseAsync(engine, Reversal, new BksTransactionKey(rid, Reversal), "r-e2b");

        Assert.Equal(BksStatus.Confirmed, state.Status);
        Assert.Equal(id, state.ReversalOf);
        Assert.Contains(BksAllowedAction.Reverse, state.AllowedActions);
        Assert.False(again.IsSuccess);
        Assert.Contains(again.Errors, error => error.Type == BksErrorType.Contract
            && error.Code is BksErrorCodes.ReversalRouteMismatch or BksErrorCodes.ReversalOfOtherCode);
    }

    private static async Task<long> ConfirmedNoteAsync(Microsoft.Extensions.DependencyInjection.ServiceProvider engine, string key)
    {
        var created = await NoteAsync(engine, "olá", key);
        Assert.True(created.IsSuccess, Errors(created));
        return created.Value!.TransactionSeqLogId;
    }

    private async Task<BksTransactionKey> PrepareOriginalAsync(
        Npgsql.NpgsqlConnection database, Microsoft.Extensions.DependencyInjection.ServiceProvider engine, string kind)
    {
        switch (kind)
        {
            case "other-tenant":
                using (var other = _kit.Engine(database, tenantId: "globex"))
                {
                    return new BksTransactionKey(await ConfirmedNoteAsync(other, "n-15"), Note);
                }

            case "other-code":
                var otherNote = await NoteAsync(engine, "olá", "n-15", OtherCode);
                return new BksTransactionKey(otherNote.Value!.TransactionSeqLogId, Note);
            case "reversal":
                return new BksTransactionKey(await ReverseByHandAsync(database, await ConfirmedNoteAsync(engine, "n-15"), Note), Note);
            case "pending":
                var pending = await PendingAsync(engine, "olá", "n-15");
                return new BksTransactionKey(pending.Value!.TransactionSeqLogId, Note);
            case "reversed":
                var reversed = await ConfirmedNoteAsync(engine, "n-15");
                await MarkReversedAsync(database, reversed);
                return new BksTransactionKey(reversed, Note);
            default:
                return new BksTransactionKey(999_999, Note);
        }
    }

    private static long? ReversalOfIn(SptCall call) => (long?)JsonNode.Parse(call.ContextJson)?["reversal_of"];

    private void Register(IServiceCollection services) => Register(services, Reversal, Note);

    private void Register(IServiceCollection services, string code, string linked) =>
        services.AddBksTransaction<NoteText, ReversalEnvelope, Created>(code, note => note
            .Envelope((seed, input) =>
            {
                _gate.Seed = seed;
                return new ReversalEnvelope(seed, input);
            })
            .Executor<ProgrammableReversal>()
            .Reverses(linked))
            .AddSingleton(_gate);

    private static async Task<BksResult<Created>> ReverseAsync(
        Microsoft.Extensions.DependencyInjection.ServiceProvider engine, string code, BksTransactionKey original, string? key)
    {
        var opened = await SessionTestKit.OpenAsync(engine);
        Assert.True(opened.IsSuccess, string.Join("; ", opened.Errors.Select(error => $"{error.Code} {error.Message}")));
        await using var session = opened.Value!;
        return await session.ReverseAsync<NoteText, Created>(
            code, original, new NoteText("estorno"), key, TestContext.Current.CancellationToken);
    }

    private sealed class ReversalSwitch
    {
        public bool Fails { get; set; }

        public bool Throws { get; set; }

        public BksEnvelopeSeed? Seed { get; set; }
    }

    private sealed class ReversalEnvelope(BksEnvelopeSeed seed, NoteText input) : BksTransactionEnvelope<Created>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { text = input.Text });

        public override BksActionMessage ToConfirmMessage(Created output) => BksActionMessage.From(new { });
    }

    private sealed class ProgrammableReversal(ReversalSwitch gate) : BksTransactionalExecutor<ReversalEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(ReversalEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Success(validation));

        protected override async Task<BksResult<Created>> ExecuteAsync(ReversalEnvelope envelope, BksSptCall<Created> persist, CancellationToken ct)
        {
            var persisted = await persist(ct);
            if (gate.Throws)
            {
                throw new InvalidOperationException("falha do executor depois da spt do Execute");
            }

            return gate.Fails && persisted.IsSuccess
                ? BksResult<Created>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, 62903, "recusa depois da spt"))
                : persisted;
        }
    }
}
