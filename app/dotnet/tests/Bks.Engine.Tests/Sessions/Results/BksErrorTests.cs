using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Architecture.Sources;
using Bks.Engine.Tests.Internal.Pipeline;
using Xunit;

namespace Bks.Engine.Tests.Sessions.Results;

public sealed class BksErrorTests
{
    private const string Consumer = "TEST.CONSUMER.CODE";

    private static readonly string[] ConsumerDoubles =
    [
        "tests/Bks.Engine.Tests/Internal/Pipeline/EndToEndTestKit.cs",
        "tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs",
        "tests/Bks.Engine.Tests/Internal/Pipeline/CatalogSwitchTests.cs",
        "tests/Bks.Engine.Tests/Sessions/TestAdapters.cs",
    ];

    [Fact]
    public void Origin_HasApplicationAt5_AndKeepsTheOthers()
    {
        Assert.True(Enum.TryParse<BksErrorOrigin>("Application", out var application), "BksErrorOrigin.Application não existe");
        Assert.Equal(5, (int)application);
        Assert.Equal(
            ["Engine", "SqlRuntime", "SqlTransaction", "SqlBusiness", "Network"],
            Enumerable.Range(0, 5).Select(value => ((BksErrorOrigin)value).ToString()));
    }

    [Fact]
    public void ConsumerDoubles_AndSampleExecutors_DoNotUseTheEngineOrigin()
    {
        var root = SourceTree.FindDotnetRoot(AppContext.BaseDirectory);
        var samples = Directory.EnumerateFiles(Path.Combine(root, "samples"), "*Executor.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

        var offenders = ConsumerDoubles.Select(relative => Path.Combine(root, relative))
            .Concat(samples)
            .Where(path => File.ReadAllText(path).Contains("BksErrorOrigin.Engine", StringComparison.Ordinal))
            .Select(path => Path.GetRelativePath(root, path))
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public void PublicConstructor_IsTheOnlyOne_AndTheSourceFactoryIsNotPublic()
    {
        var constructor = Assert.Single(typeof(BksError).GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        var parameters = constructor.GetParameters();

        Assert.Equal(
            [typeof(BksErrorType), typeof(BksErrorOrigin), typeof(int), typeof(string), typeof(string), typeof(string)],
            parameters.Select(parameter => parameter.ParameterType));
        Assert.Equal([false, false, false, false, true, true], parameters.Select(parameter => parameter.IsOptional));
        Assert.DoesNotContain(typeof(BksError).GetMethods(BindingFlags.Public | BindingFlags.Static),
            method => method.ReturnType == typeof(BksError));
    }

    [Fact]
    public async Task ConsumerCodeEqualToTheEngines_PassesThroughWithItsOrigin()
    {
        using var provider = PipelineTestKit.Build(new PortLog(), configure: services => services
            .AddBksTransaction<PipelineTestKit.NoteInput, PipelineTestKit.NoteEnvelope, PipelineTestKit.NoteOutput>(Consumer, note => note
                .Envelope((seed, input) => new PipelineTestKit.NoteEnvelope(seed, input)).Executor<ConsumerRefusal>()));

        var result = await PipelineTestKit.ExecuteAsync<PipelineTestKit.NoteOutput>(provider, "k-e26", Consumer);

        Assert.Equal(
            (BksErrorCodes.UnexpectedExecutionFailure, ConsumerRefusal.Application),
            (result.Errors[0].Code, result.Errors[0].Origin));
    }

    private sealed class ConsumerRefusal
        : BksTransactionalExecutor<PipelineTestKit.NoteEnvelope, PipelineTestKit.NoteOutput, PipelineTestKit.NoteOutput>
    {
        public const BksErrorOrigin Application = (BksErrorOrigin)5;

        protected override Task<BksResult<PipelineTestKit.NoteOutput>> ApplyRuleAsync(
            PipelineTestKit.NoteEnvelope envelope, PipelineTestKit.NoteOutput validation, CancellationToken ct) =>
            Task.FromResult(BksResult<PipelineTestKit.NoteOutput>.Failure(
                new BksError(BksErrorType.Infrastructure, Application, BksErrorCodes.UnexpectedExecutionFailure, "falha do consumidor")));
    }
}
