using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sessions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bks.Engine.Tests.Internal.Pipeline;

/// <summary>A nota registrada sobre portas internas dubladas, e o que cada dublê gravou.</summary>
internal static class PipelineTestKit
{
    public const string Note = "SAMPLE.NOTE";

    public static readonly NoteInput Hello = new("olá");

    /// <summary>O schema de entrada da nota: o texto, e nada mais.</summary>
    public const string NoteInputSchema = """
        {
          "$schema": "http://json-schema.org/draft-07/schema#",
          "type": "object",
          "properties": { "text": { "type": "string" } },
          "required": ["text"],
          "additionalProperties": false
        }
        """;

    /// <summary>A linha do catálogo da nota: log e idempotência ligados, a regra na aplicação.</summary>
    public static CatalogEntry NoteRow(bool writesLog = true, bool usesIdempotency = true, bool ruleInSpt = false) =>
        new(Note, 1, "bks_sample.spt_sample_note", NoteInputSchema, "{}", 30, writesLog, usesIdempotency, ruleInSpt);

    /// <summary>Um provedor com o motor, a nota e os dublês; o autorizador é trocado quando dado.</summary>
    public static ServiceProvider Build(
        PortLog log, CatalogEntry? row = null, IBksAuthorizer? authorizer = null, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddBksEngine(SessionTestKit.Options())
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Note, note => note
                .Envelope((seed, input) =>
                {
                    log.EnvelopeCalls++;
                    return new NoteEnvelope(seed, input);
                })
                .Executor<NoteExecutor>());
        services.AddSingleton<ICatalogReader>(new FakeCatalog(log, row ?? NoteRow()));
        services.AddSingleton<IIdempotencyStore>(new FakeKeyStore(log));
        services.AddSingleton<ISptRunner>(new FakeRunner(log));
        services.AddSingleton<ITransactionLogReader>(new FakeLogReader());
        if (authorizer is not null)
        {
            services.AddSingleton(authorizer);
        }

        configure?.Invoke(services);

        return services.BuildServiceProvider();
    }

    /// <summary>Abre uma sessão com o cabeçalho padrão e roda a nota.</summary>
    public static async Task<BksResult<TOut>> ExecuteAsync<TOut>(
        ServiceProvider provider, string? key, string code = Note, CancellationToken? ct = null)
    {
        var opened = await SessionTestKit.OpenAsync(provider);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        return await session.ExecuteAsync<NoteInput, TOut>(code, Hello, key, ct ?? TestContext.Current.CancellationToken);
    }

    /// <summary>A falha traz o erro técnico primeiro e o Business padrão das options por último.</summary>
    public static void AssertFailure<T>(BksResult<T> result, BksErrorType type, int code)
    {
        Assert.False(result.IsSuccess);
        Assert.Equal(2, result.Errors.Count);
        Assert.Equal(type, result.Errors[0].Type);
        Assert.Equal(code, result.Errors[0].Code);
        Assert.Equal(BksErrorType.Business, result.Errors[1].Type);
        Assert.Equal(60999, result.Errors[1].Code);
    }

    public sealed record NoteInput(string Text);

    public sealed record NoteOutput(long TransactionSeqLogId);

    public sealed class NoteEnvelope(BksEnvelopeSeed seed, NoteInput input) : BksTransactionEnvelope<NoteOutput>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { input.Text });
    }

    public sealed class NoteExecutor : BksTransactionalExecutor<NoteEnvelope, NoteOutput, NoteOutput>
    {
        protected override Task<BksResult<NoteOutput>> ApplyRuleAsync(NoteEnvelope envelope, NoteOutput validation, CancellationToken ct) =>
            Task.FromResult(BksResult<NoteOutput>.Success(validation));
    }
}

/// <summary>O log com a transação 1 da nota pendente, gravada com o cabeçalho da convenção e sem chave.</summary>
internal sealed class FakeLogReader : ITransactionLogReader
{
    public Task<BksResult<RecordedTransaction?>> ReadAsync(string tenantId, long transactionSeqLogId, CancellationToken ct) =>
        Task.FromResult(BksResult<RecordedTransaction?>.Success(Line(transactionSeqLogId)));

    public Task<BksResult<KeyedRead>> ReadByKeyAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct) =>
        Task.FromResult(BksResult<KeyedRead>.Success(new KeyedRead(Line(1), null)));

    public Task<BksResult<IReadOnlyList<KeyStep>>> ReadTrailAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct) =>
        Task.FromResult(BksResult<IReadOnlyList<KeyStep>>.Success([]));

    private static RecordedTransaction Line(long id) => new(
        id, PipelineTestKit.Note, "u-1", "dev-1", "wallet", null, null, false, false, null,
        """{"input": {"text": "olá"}, "output": {"transactionSeqLogId": 1}}""", null, null,
        DateTimeOffset.UnixEpoch, null, null, null);
}

/// <summary>Quantas vezes cada porta dublada e a fábrica do envelope foram chamadas.</summary>
internal sealed class PortLog
{
    public int CatalogCalls { get; set; }

    public int KeyCalls { get; set; }

    public int RunnerCalls { get; set; }

    public int EnvelopeCalls { get; set; }

    public bool NothingAfterTheCatalog => KeyCalls == 0 && RunnerCalls == 0 && EnvelopeCalls == 0;
}

internal sealed class FakeCatalog(PortLog log, CatalogEntry row) : ICatalogReader
{
    public Task<BksResult<CatalogEntry>> ReadAsync(string transactionCode, CancellationToken ct)
    {
        log.CatalogCalls++;
        return Task.FromResult(BksResult<CatalogEntry>.Success(row));
    }
}

internal sealed class FakeKeyStore(PortLog log) : IIdempotencyStore
{
    public Task<BksResult<KeyOutcome>> ReadAsync(BksTransactionContext context, CancellationToken ct)
    {
        log.KeyCalls++;
        return Task.FromResult(BksResult<KeyOutcome>.Success(KeyOutcome.Absent));
    }

    public Task<BksResult<int>> RequestAsync(BksTransactionContext context, CancellationToken ct)
    {
        log.KeyCalls++;
        return Task.FromResult(BksResult<int>.Success(1));
    }

    public Task<BksResult<int>> AwaitDecisionAsync(BksTransactionContext context, long transactionId, string? rawData, CancellationToken ct)
    {
        log.KeyCalls++;
        return Task.FromResult(BksResult<int>.Success(1));
    }

    public Task<BksResult<int>> FailAsync(BksTransactionContext context, BksError error, CancellationToken ct)
    {
        log.KeyCalls++;
        return Task.FromResult(BksResult<int>.Success(1));
    }

    public Task<BksResult<int>> CloseUnloggedAsync(BksTransactionContext context, BksError error, CancellationToken ct)
    {
        log.KeyCalls++;
        return Task.FromResult(BksResult<int>.Success(1));
    }

    public Task<BksResult<int>> RecordAttemptAsync(BksTransactionContext context, BksAction action, BksError error, CancellationToken ct)
    {
        log.KeyCalls++;
        return Task.FromResult(BksResult<int>.Success(1));
    }
}

internal sealed class FakeRunner(PortLog log) : ISptRunner
{
    public Task<BksResult<SptOutcome>> RunAsync(SptCall call, CancellationToken ct)
    {
        log.RunnerCalls++;
        return Task.FromResult(BksResult<SptOutcome>.Success(new SptOutcome(0, "{}", null, 0)));
    }
}

/// <summary>Grava toda chamada e autoriza, ou recusa com o motivo dado.</summary>
internal sealed class RecordingAuthorizer(string? refusal = null) : IBksAuthorizer
{
    public List<(BksIdentity Identity, string Code, BksAction Action)> Calls { get; } = [];

    public Task<BksResult<bool>> AuthorizeAsync(BksIdentity identity, string transactionCode, BksAction action, CancellationToken ct)
    {
        Calls.Add((identity, transactionCode, action));
        return Task.FromResult(refusal is null
            ? BksResult<bool>.Success(true)
            : BksResult<bool>.Failure(new BksError(BksErrorType.Security, BksErrorOrigin.Application, 1, refusal)));
    }
}

internal sealed class ThrowingAuthorizer : IBksAuthorizer
{
    public Task<BksResult<bool>> AuthorizeAsync(BksIdentity identity, string transactionCode, BksAction action, CancellationToken ct) =>
        throw new InvalidOperationException("autorizador quebrado");
}

/// <summary>Captura os spans encerrados do motor enquanto está vivo.</summary>
internal sealed class SpanCapture : IDisposable
{
    private readonly ActivityListener _listener;

    public SpanCapture()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == BksDiagnostics.SourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = Stopped.Add,
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public List<Activity> Stopped { get; } = [];

    public Activity Single(string name) => Assert.Single(Stopped, activity => activity.OperationName == name);

    public void Dispose() => _listener.Dispose();
}
