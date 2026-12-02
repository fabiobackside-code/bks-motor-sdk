using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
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
    private const string Entry = "BksSession.ExecuteAsync";
    private const string Runner = "PostgreSqlSptRunner.RunAsync";
    private const string PathSection = "### O caminho salto a salto";

    [Fact]
    public async Task FromExecuteAsyncToTheRunner_AtMostSixEngineMethods()
    {
        var between = await PathToTheRunnerAsync();

        Assert.True(between.Count <= MaxBetween, string.Join(" → ", between));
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
        return Between(runner.Execute!);
    }

    private static List<string> Between(StackTrace stack)
    {
        var engine = typeof(BksSession).Assembly;
        var names = stack.GetFrames()
            .Select(frame => frame.GetMethod())
            .Where(method => method?.DeclaringType?.Assembly == engine)
            .Select(method => OriginOf(method!))
            .Reverse()
            .ToList();
        var entry = names.IndexOf(Entry);
        Assert.True(entry >= 0, string.Join(" → ", names));
        var path = new List<string>();
        foreach (var name in names.Skip(entry + 1).Where(name => name != Entry))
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

    private sealed class StackRunner : ISptRunner
    {
        public StackTrace? Execute { get; private set; }

        public Task<BksResult<SptOutcome>> RunAsync(SptCall call, CancellationToken ct)
        {
            if (RecordingRunner.Has(call, BksAction.Execute))
            {
                Execute = new StackTrace(false);
            }

            return Task.FromResult(BksResult<SptOutcome>.Success(RecordingRunner.Ok(call)));
        }
    }
}
