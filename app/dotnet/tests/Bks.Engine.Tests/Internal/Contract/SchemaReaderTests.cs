using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Architecture.Sources;
using Bks.Engine.Tests.Internal.Pipeline;
using Xunit;

namespace Bks.Engine.Tests.Internal.Contract;

public sealed partial class SchemaReaderTests
{
    [Fact]
    public void Engine_HasNoSynchronousBlockOnATask()
    {
        var blocking = SourceTree.ReadEngineSources(AppContext.BaseDirectory)
            .Where(file => SynchronousBlock().IsMatch(file.Content))
            .Select(file => file.RelativePath)
            .ToList();

        Assert.Empty(blocking);
    }

    [Fact]
    public async Task UnreadableSchema_Returns50102_AndTagsTheExceptionType()
    {
        using var spans = new SpanCapture();
        using var provider = PipelineTestKit.Build(new PortLog(), PipelineTestKit.NoteRow() with { InputSchema = "\"{ não é json\"" });
        using var test = new Activity("test-78").Start();

        var result = await PipelineTestKit.ExecuteAsync<PipelineTestKit.NoteOutput>(provider, "k-78");

        PipelineTestKit.AssertFailure(result, BksErrorType.Infrastructure, BksErrorCodes.CatalogEntryUnreadable);
        Assert.Contains(spans.Stopped.ToList(), span =>
            span.TraceId == test.TraceId && span.GetTagItem(BksDiagnostics.ExceptionTypeTag) is string { Length: > 0 });
    }

    [Fact]
    public async Task CancelledToken_DuringTheRead_Propagates()
    {
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ReadAsync(new SchemaReader(), PipelineTestKit.NoteInputSchema, cancelled.Token));
    }

    [Fact]
    public async Task HundredParallelReads_OfAnEmptyCache_ShareOneSchema()
    {
        var reader = new SchemaReader();

        var schemas = await Task.WhenAll(Enumerable.Range(0, 100)
            .Select(_ => Task.Run(() => ReadAsync(reader, PipelineTestKit.NoteInputSchema, CancellationToken.None))));

        Assert.Single(schemas.Distinct(ReferenceEqualityComparer.Instance));
    }

    private static async Task<object?> ReadAsync(SchemaReader reader, string text, CancellationToken ct)
    {
        var read = typeof(SchemaReader).GetMethod("ReadAsync", BindingFlags.Public | BindingFlags.Instance, [typeof(string), typeof(CancellationToken)]);
        Assert.True(read is not null, "SchemaReader.ReadAsync(string, CancellationToken) não existe");
        var task = (Task)read!.Invoke(reader, [text, ct])!;
        await task;
        return task.GetType().GetProperty("Result")!.GetValue(task);
    }

    [GeneratedRegex(@"GetAwaiter\(\)\s*\.GetResult\(\)|\.Wait\(\)|\.Result\b(?!\s*[<(])")]
    private static partial Regex SynchronousBlock();
}
