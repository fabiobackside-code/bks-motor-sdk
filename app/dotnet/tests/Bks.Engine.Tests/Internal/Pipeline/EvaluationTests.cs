using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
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
public sealed class EvaluationTests(PostgreSqlFixture fixture)
{
    private const string Contract = "TEST.EVAL.CONTRACT";
    private const string RuleRefuses = "TEST.EVAL.RULE";
    private const string WithPost = "TEST.EVAL.POST";
    private const string RequiresOther = """{ "type": "object", "required": ["other"] }""";

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);

    private readonly EndToEndTestKit _kit = new(fixture);
    private readonly PostProcessingProbe _post = new();

    public static TheoryData<string, string, string> RefusalPoints => new()
    {
        { "contrato", Contract, "ok" },
        { "validação da entrada", ValidationStepTests.Validated, "invalido" },
        { "Validate da spt", ValidationStepTests.Validated, "" },
        { "regra do ApplyRuleAsync", RuleRefuses, "ok" },
        { "regra na spt", ParitySpt, "recusar" },
    };

    [Fact]
    public async Task AcceptedEvaluation_ReturnsTrue_SendsOnlyValidate_AndWritesNothing()
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);
        var before = await SnapshotAsync(database);

        var result = await EvaluateAsync(engine, WithPost, "ok");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.True(result.Value);
        Assert.Equal([(int)BksAction.Validate], _kit.Calls.Masks);
        Assert.Equal(before, await SnapshotAsync(database));
        Assert.Equal(0, _post.Runs);
    }

    [Theory]
    [MemberData(nameof(RefusalPoints))]
    public async Task Refusal_IsTheSameAsTheExecution(string point, string code, string text)
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);

        var evaluated = await EvaluateAsync(engine, code, text);
        var executed = await NoteAsync(engine, text, $"a-20-{code}-{text}", code);

        Assert.False(executed.IsSuccess, point);
        Assert.False(evaluated.IsSuccess, $"{point}: a avaliação aceitou");
        Assert.Equal(executed.Errors.Select(error => error.Code), evaluated.Errors.Select(error => error.Code));
        if (code == ParitySpt)
        {
            Assert.Equal(0, _kit.Parity.RuleCalls);
        }
    }

    [Fact]
    public async Task TheKey_ExecutesAfterTheEvaluation_AsItsFirstCall()
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);

        var evaluated = await EvaluateAsync(engine, WithPost, "ok");
        _kit.Calls.Clear();
        var executed = await NoteAsync(engine, "ok", "a-21", WithPost);

        Assert.True(evaluated.IsSuccess, Errors(evaluated));
        Assert.True(executed.IsSuccess, Errors(executed));
        Assert.Contains(_kit.Calls.Masks, mask => (mask & (int)BksAction.Execute) != 0);
        Assert.Contains(_kit.Calls.Masks, mask => (mask & (int)BksAction.Confirm) != 0);
        Assert.Equal("2,", await KeyStateAsync(database, "a-21"));
        Assert.Equal(1L, await CountAsync(database, "bks.idempotency_attempt", "idempotency_key = 'a-21' AND sequence = 1 AND action & 2 = 2"));
    }

    [Fact]
    public async Task Evaluation_AsksTheAuthorizerForValidate()
    {
        var authorizer = new RecordingAuthorizer();
        await using var database = await DatabaseAsync();
        using var engine = Engine(database, services => services.AddSingleton<IBksAuthorizer>(authorizer));

        var result = await EvaluateAsync(engine, ValidationStepTests.Validated, "ok");

        Assert.True(result.IsSuccess, Errors(result));
        Assert.Equal([BksAction.Validate], authorizer.Calls.Select(call => call.Action));
    }

    [Fact]
    public async Task EvaluationOfAReversalCode_Refuses40013_WithoutTheSpt()
    {
        await using var database = await DatabaseAsync();
        using var engine = Engine(database);

        var result = await EvaluateAsync(engine, ValidationStepTests.ValidatedReversal, "ok");

        Assert.Single(result.Errors, error => error.Code == BksErrorCodes.ReversalRouteMismatch);
        Assert.Empty(_kit.Calls.Spt);
    }

    [Fact]
    public async Task EvaluationWhileTheSessionIsInUse_Refuses40009()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var runner = new RecordingRunner { HoldExecute = release };
        using var provider = ExecutorTestKit.Build(runner);
        var opened = await SessionTestKit.OpenAsync(provider);
        await using var session = opened.Value!;
        var ct = TestContext.Current.CancellationToken;

        var first = session.ExecuteAsync<PipelineTestKit.NoteInput, PipelineTestKit.NoteOutput>(PipelineTestKit.Note, PipelineTestKit.Hello, "k-b7", ct);
        await runner.ExecuteReached.Task.WaitAsync(Patience, ct);

        var evaluated = await session.EvaluateAsync(PipelineTestKit.Note, PipelineTestKit.Hello, ct);

        Assert.Single(evaluated.Errors, error => error.Code == BksErrorCodes.ConcurrentSessionUse);
        release.SetResult();
        Assert.True((await first.WaitAsync(Patience, ct)).IsSuccess);
    }

    private async Task<NpgsqlConnection> DatabaseAsync()
    {
        var database = await ValidationStepTests.DatabaseAsync(_kit);
        await WriteCatalogAsync(database, Contract);
        await ReplaceSchemaAsync(database, Contract, RequiresOther);
        await WriteCatalogAsync(database, RuleRefuses);
        await WriteCatalogAsync(database, WithPost);
        return database;
    }

    private ServiceProvider Engine(NpgsqlConnection database, Action<IServiceCollection>? configure = null) =>
        ValidationStepTests.Engine(_kit, database, services =>
        {
            services.AddSingleton(_post);
            services.AddBksTransaction<NoteText, NoteEnvelope, Created>(Contract, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<ApprovingNote>());
            services.AddBksTransaction<NoteText, NoteEnvelope, Created>(RuleRefuses, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<RefusingWith62905>().Validation<TextValidation>());
            services.AddBksTransaction<NoteText, NoteEnvelope, Created>(WithPost, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<ApprovingNote>()
                .Validation<TextValidation>().PostProcessing<CountingPostProcessing>(critical: false));
            configure?.Invoke(services);
        });

    private static async Task<BksResult<bool>> EvaluateAsync(ServiceProvider engine, string code, string text)
    {
        var opened = await SessionTestKit.OpenAsync(engine);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        return await session.EvaluateAsync(code, new NoteText(text), TestContext.Current.CancellationToken);
    }

    private sealed class RefusingWith62905 : BksTransactionalExecutor<NoteEnvelope, Created, Created>
    {
        protected override Task<BksResult<Created>> ApplyRuleAsync(NoteEnvelope envelope, Created validation, CancellationToken ct) =>
            Task.FromResult(BksResult<Created>.Failure(new BksError(BksErrorType.Business, BksErrorOrigin.Application, 62905, "recusa da regra")));
    }
}
