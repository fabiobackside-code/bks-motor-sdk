using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Internal.Session;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Architecture.Sources;
using Bks.Engine.Tests.Internal.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Architecture;

public sealed partial class ExecutionPathTests
{
    private const int MaxBetween = 6;
    private const int MaxBetweenOfTheNewRoutes = 7;
    private const string Entry = "BksSession.ExecuteAsync";
    private const string Runner = "PostgreSqlSptRunner.RunAsync";
    private const string PathSection = "### O caminho salto a salto";

    [Fact]
    public async Task FromExecuteAsyncToTheRunner_AtMostSixEngineMethods()
    {
        var between = await PathToTheRunnerAsync();

        Assert.True(between.Count <= MaxBetween, string.Join(" → ", between));
    }

    [Theory]
    [InlineData("ExecutePendingAsync")]
    [InlineData(DecisionTestKit.Confirm)]
    [InlineData(DecisionTestKit.Cancel)]
    [InlineData("EvaluateAsync")]
    public async Task FromTheNewRoutesToTheRunner_AtMostSevenEngineMethods(string route)
    {
        var between = await PathOfTheRouteAsync(route);

        Assert.True(between.Count <= MaxBetweenOfTheNewRoutes, string.Join(" → ", between));
    }

    [Theory]
    [InlineData("RecoverAsync")]
    [InlineData("RecoverByKeyAsync")]
    public async Task FromTheRecoveryRoutesToTheLogReader_AtMostSevenEngineMethods(string route)
    {
        var reader = new StackReader();
        using var provider = Build(new PortLog(), NoteRow(usesIdempotency: false),
            configure: services => services.AddSingleton<ITransactionLogReader>(reader));
        var opened = await Sessions.SessionTestKit.OpenAsync(provider);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        var ct = TestContext.Current.CancellationToken;

        var result = route == "RecoverAsync"
            ? await session.RecoverAsync(new Bks.Engine.Sessions.BksTransactionKey(1, Note), ct)
            : await session.RecoverByKeyAsync(Note, "k-1", ct);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(error => $"{error.Code} {error.Message}")));
        Assert.NotNull(reader.Read);
        var between = Between(reader.Read!, $"BksSession.{route}");
        Assert.True(between.Count <= MaxBetweenOfTheNewRoutes, string.Join(" → ", between));
    }

    [Fact]
    public async Task FromTheClosingRouteToTheKeyStore_AtMostSevenEngineMethods()
    {
        var store = new StackKeyStore();
        using var provider = Build(new PortLog(), NoteRow(usesIdempotency: true), configure: services =>
        {
            services.AddSingleton<ITransactionLogReader>(new AgedKeyReader());
            services.AddSingleton<IIdempotencyStore>(store);
        });
        var opened = await Sessions.SessionTestKit.OpenAsync(provider);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;

        var result = await session.CloseUnknownAsync(Note, "k-1", TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(error => $"{error.Code} {error.Message}")));
        Assert.NotNull(store.Fail);
        var between = Between(store.Fail!, "BksSession.CloseUnknownAsync");
        Assert.True(between.Count <= MaxBetweenOfTheNewRoutes, string.Join(" → ", between));
    }

    [Fact]
    public async Task FromTheReversalRouteToTheRunner_AtMostSevenEngineMethods()
    {
        var runner = new StackRunner();
        using var provider = Build(new PortLog(), NoteRow(usesIdempotency: false), configure: services =>
        {
            services.AddSingleton<ISptRunner>(runner);
            services.AddSingleton<ITransactionLogReader>(new ConfirmedReader());
            services.AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>("SAMPLE.NOTE.REVERSAL", note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<NoteExecutor>().Reverses(Note));
        });
        var opened = await Sessions.SessionTestKit.OpenAsync(provider);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;

        var result = await session.ReverseAsync<NoteInput, NoteOutput>(
            "SAMPLE.NOTE.REVERSAL", new Bks.Engine.Sessions.BksTransactionKey(1, Note), Hello, null, TestContext.Current.CancellationToken);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(error => $"{error.Code} {error.Message}")));
        Assert.NotNull(runner.Execute);
        var between = Between(runner.Execute!, "BksSession.ReverseAsync");
        Assert.True(between.Count <= MaxBetweenOfTheNewRoutes, string.Join(" → ", between));
    }

    [Fact]
    public void Decision_IsAnInternalTypeOfItsOwnInThePipeline()
    {
        var decision = typeof(BksSession).Assembly.GetTypes().Where(type =>
            type.Namespace == "Bks.Engine.Internal.Pipeline" && !type.IsPublic && type.Name.StartsWith("Decision", StringComparison.Ordinal));

        Assert.NotEmpty(decision);
    }

    [Fact]
    public void PostgreSqlRunner_CallsTheDriverInTheMethodThatRunsTheCall()
    {
        var source = File.ReadAllText(Path.Combine(
            SourceTree.FindDotnetRoot(AppContext.BaseDirectory), "src/Bks.Engine/Internal/Database/PostgreSql/PostgreSqlSptRunner.cs"));

        var run = Assert.Single(MethodLength.Of(source), method => method.Name == "RunAsync");
        Assert.Contains("ExecuteReaderAsync", run.Body, StringComparison.Ordinal);
    }

    [Fact]
    public void CompleteExecution_LeavesTheKeyAndTheCacheToTheIdempotencyStep()
    {
        var source = File.ReadAllText(Path.Combine(
            SourceTree.FindDotnetRoot(AppContext.BaseDirectory), "src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs"));

        Assert.All(new[] { "IIdempotencyStore", "IBksIdempotencyCache", "Keys.ReadAsync(", "Keys.RequestAsync(" }, forbidden =>
            Assert.DoesNotContain(forbidden, source, StringComparison.Ordinal));
        Assert.Contains("Keys.ClaimAsync<TOut>(", source, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Path_IsTheOneOfTheArchitectureDocument()
    {
        var documented = DocumentedPath();
        var between = await PathToTheRunnerAsync();

        Assert.True(documented.Count >= 2, $"o ARCHITECTURE.md não tem a seção {PathSection} com a tabela dos saltos");
        Assert.Equal(Entry, documented[0]);
        Assert.Equal(Runner, documented[^1]);
        Assert.Equal(documented.Skip(1).SkipLast(1), between);
    }

    private static async Task<IReadOnlyList<string>> PathToTheRunnerAsync()
    {
        var runner = new StackRunner();
        using var provider = Build(new PortLog(), NoteRow(usesIdempotency: false),
            configure: services => services.AddSingleton<ISptRunner>(runner));

        var result = await ExecuteAsync<NoteOutput>(provider, null);

        Assert.True(result.IsSuccess);
        Assert.NotNull(runner.Execute);
        return Between(runner.Execute!, Entry);
    }

    private static async Task<IReadOnlyList<string>> PathOfTheRouteAsync(string route)
    {
        var action = route switch
        {
            "ExecutePendingAsync" => BksAction.Execute,
            "EvaluateAsync" => BksAction.Validate,
            DecisionTestKit.Confirm => BksAction.Confirm,
            _ => BksAction.Cancel,
        };
        var runner = new StackRunner(action);
        using var provider = Build(new PortLog(), NoteRow(usesIdempotency: false),
            configure: services => services.AddSingleton<ISptRunner>(runner));
        var opened = await Sessions.SessionTestKit.OpenAsync(provider);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        var ct = TestContext.Current.CancellationToken;

        var errors = action switch
        {
            BksAction.Execute => (await session.ExecutePendingAsync<NoteInput, NoteOutput>(Note, Hello, null, ct)).Errors,
            BksAction.Validate => (await session.EvaluateAsync(Note, Hello, ct)).Errors,
            _ => (await DecisionTestKit.DecideAsync<NoteOutput>(session, route, new Bks.Engine.Sessions.BksTransactionKey(1, Note), null, ct)).Errors,
        };

        Assert.True(errors.Count == 0, string.Join("; ", errors.Select(error => $"{error.Code} {error.Message}")));
        Assert.NotNull(runner.Execute);
        return Between(runner.Execute!, $"BksSession.{route}");
    }

    private static List<string> Between(StackTrace stack, string entryName)
    {
        var engine = typeof(BksSession).Assembly;
        var names = stack.GetFrames()
            .Select(frame => frame.GetMethod())
            .Where(method => method?.DeclaringType?.Assembly == engine)
            .Select(method => OriginOf(method!))
            .Reverse()
            .ToList();
        var entry = names.IndexOf(entryName);
        Assert.True(entry >= 0, string.Join(" → ", names));
        var path = new List<string>();
        foreach (var name in names.Skip(entry + 1).Where(name => name != entryName))
        {
            if (path.Count == 0 || path[^1] != name)
            {
                path.Add(name);
            }
        }

        return path;
    }

    private static string OriginOf(MethodBase method)
    {
        var type = method.DeclaringType!;
        var name = method.Name;
        while (type.Name.StartsWith('<') && type.DeclaringType is not null)
        {
            if (!type.Name.StartsWith("<>c", StringComparison.Ordinal))
            {
                name = type.Name;
            }

            type = type.DeclaringType;
        }

        var origin = Generated().Match(name);
        return $"{type.Name.Split('`')[0]}.{(origin.Success ? origin.Groups["name"].Value : name)}";
    }

    private static List<string> DocumentedPath()
    {
        var text = File.ReadAllText(Path.Combine(SourceTree.FindDotnetRoot(AppContext.BaseDirectory), "ARCHITECTURE.md"));
        var start = text.IndexOf(PathSection, StringComparison.Ordinal);
        if (start < 0)
        {
            return [];
        }

        var section = text[(start + PathSection.Length)..];
        var next = section.IndexOf("\n#", StringComparison.Ordinal);
        return HopRow().Matches(next < 0 ? section : section[..next]).Select(match => match.Groups["hop"].Value).ToList();
    }

    [GeneratedRegex(@"^<+(?<name>\w+)>")]
    private static partial Regex Generated();

    [GeneratedRegex(@"^\|\s*\d+\s*\|\s*`(?<hop>[\w]+\.[\w]+)`", RegexOptions.Multiline)]
    private static partial Regex HopRow();

    private sealed class StackReader : ITransactionLogReader
    {
        private readonly FakeLogReader _inner = new();

        public StackTrace? Read { get; private set; }

        public Task<BksResult<RecordedTransaction?>> ReadAsync(string tenantId, long transactionSeqLogId, CancellationToken ct)
        {
            Read = new StackTrace(false);
            return _inner.ReadAsync(tenantId, transactionSeqLogId, ct);
        }

        public Task<BksResult<KeyedRead>> ReadByKeyAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct)
        {
            Read = new StackTrace(false);
            return _inner.ReadByKeyAsync(tenantId, channel, idempotencyKey, ct);
        }

        public Task<BksResult<IReadOnlyList<KeyStep>>> ReadTrailAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct) =>
            _inner.ReadTrailAsync(tenantId, channel, idempotencyKey, ct);
    }

    private sealed class ConfirmedReader : ITransactionLogReader
    {
        public Task<BksResult<RecordedTransaction?>> ReadAsync(string tenantId, long transactionSeqLogId, CancellationToken ct) =>
            Task.FromResult(BksResult<RecordedTransaction?>.Success(new RecordedTransaction(
                transactionSeqLogId, Note, "u-1", "dev-1", "wallet", null, null, true, false, null, null, null, null,
                DateTimeOffset.UnixEpoch, null, null, null)));

        public Task<BksResult<KeyedRead>> ReadByKeyAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct) =>
            Task.FromResult(BksResult<KeyedRead>.Success(new KeyedRead(null, null)));

        public Task<BksResult<IReadOnlyList<KeyStep>>> ReadTrailAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct) =>
            Task.FromResult(BksResult<IReadOnlyList<KeyStep>>.Success([]));
    }

    private sealed class AgedKeyReader : ITransactionLogReader
    {
        private int _reads;

        public Task<BksResult<RecordedTransaction?>> ReadAsync(string tenantId, long transactionSeqLogId, CancellationToken ct) =>
            Task.FromResult(BksResult<RecordedTransaction?>.Success(null));

        public Task<BksResult<KeyedRead>> ReadByKeyAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct) =>
            Task.FromResult(BksResult<KeyedRead>.Success(new KeyedRead(
                null, new KeyState(System.Threading.Interlocked.Increment(ref _reads) > 1 ? 3 : 1, Note, "u-1", "dev-1", 3600))));

        public Task<BksResult<IReadOnlyList<KeyStep>>> ReadTrailAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct) =>
            Task.FromResult(BksResult<IReadOnlyList<KeyStep>>.Success(_reads > 1
                ? [new KeyStep(BksAction.Execute, 3, BksErrorCodes.ExecutionClosed, null, DateTimeOffset.UnixEpoch)]
                : []));
    }

    private sealed class StackKeyStore : IIdempotencyStore
    {
        private readonly FakeKeyStore _inner = new(new PortLog());

        public StackTrace? Fail { get; private set; }

        public Task<BksResult<KeyOutcome>> ReadAsync(BksTransactionContext context, CancellationToken ct) => _inner.ReadAsync(context, ct);

        public Task<BksResult<int>> RequestAsync(BksTransactionContext context, CancellationToken ct) => _inner.RequestAsync(context, ct);

        public Task<BksResult<int>> AwaitDecisionAsync(BksTransactionContext context, long transactionId, string? rawData, CancellationToken ct) =>
            _inner.AwaitDecisionAsync(context, transactionId, rawData, ct);

        public Task<BksResult<int>> FailAsync(BksTransactionContext context, BksError error, CancellationToken ct) =>
            _inner.FailAsync(context, error, ct);

        public Task<BksResult<int>> CloseUnloggedAsync(BksTransactionContext context, BksError error, CancellationToken ct)
        {
            Fail = new StackTrace(false);
            return _inner.CloseUnloggedAsync(context, error, ct);
        }

        public Task<BksResult<int>> RecordAttemptAsync(BksTransactionContext context, BksAction action, BksError error, CancellationToken ct) =>
            _inner.RecordAttemptAsync(context, action, error, ct);
    }

    private sealed class StackRunner(BksAction captured = BksAction.Execute) : ISptRunner
    {
        public StackTrace? Execute { get; private set; }

        public Task<BksResult<SptOutcome>> RunAsync(SptCall call, CancellationToken ct)
        {
            if (RecordingRunner.Has(call, captured))
            {
                Execute = new StackTrace(false);
            }

            return Task.FromResult(BksResult<SptOutcome>.Success(RecordingRunner.Ok(call)));
        }
    }
}
