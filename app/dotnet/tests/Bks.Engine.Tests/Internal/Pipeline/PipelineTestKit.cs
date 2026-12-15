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
            ActivityStopped = Stopped.Enqueue,
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public System.Collections.Concurrent.ConcurrentQueue<Activity> Stopped { get; } = new();

    public Activity Single(string name) => Assert.Single(Stopped, activity => activity.OperationName == name);

    public void Dispose() => _listener.Dispose();
}

/// <summary>A validação de teste da nota: recusa <c>"invalido"</c> com <c>62901</c> e lança com <c>"lanca"</c>.</summary>
internal sealed class TextValidation : BksValidationStep<EndToEndTestKit.NoteText>
{
    public const int RefusalCode = 62901;

    protected override Task<BksResult<bool>> ValidateAsync(EndToEndTestKit.NoteText input, CancellationToken ct) => input.Text switch
    {
        "invalido" => Task.FromResult(BksResult<bool>.Failure(
            new BksError(BksErrorType.Business, BksErrorOrigin.Application, RefusalCode, "texto inválido"))),
        "lanca" => throw new InvalidOperationException("falha da validação de teste"),
        _ => Task.FromResult(BksResult<bool>.Success(true)),
    };
}

/// <summary>Quantas vezes o pós-processamento de teste rodou.</summary>
internal sealed class PostProcessingProbe
{
    private int _runs;

    public int Runs => Volatile.Read(ref _runs);

    public void Ran() => Interlocked.Increment(ref _runs);
}

/// <summary>O pós-processamento de teste da nota: só conta que rodou.</summary>
internal sealed class CountingPostProcessing(PostProcessingProbe probe)
    : BksPostProcessingStep<EndToEndTestKit.NoteEnvelope, EndToEndTestKit.Created>
{
    protected override Task<BksResult<bool>> ProcessAsync(
        EndToEndTestKit.NoteEnvelope envelope, BksResult<EndToEndTestKit.Created> outcome,
        BksPendingDecision<EndToEndTestKit.Created> decision, CancellationToken ct)
    {
        probe.Ran();
        return Task.FromResult(BksResult<bool>.Success(true));
    }
}

/// <summary>O que o pós-processamento programável faz depois de registrar a chamada.</summary>
public enum PostBehavior
{
    Succeeds,
    Refuses,
    Throws,
    Confirms,
    ConfirmsQuietly,
    ConfirmsTwice,
    ConfirmsThenRefuses,
    Cancels,
    CancelsToken,
    TimesOut,
}

/// <summary>Um serviço <c>Scoped</c>, para o teste distinguir o escopo da sessão do escopo do pós-processamento.</summary>
internal sealed class ScopeMarker;

/// <summary>O que o pós-processamento programável recebeu e viu ao terminar; a decisão é a última que ele pediu.</summary>
internal sealed record PostRun(
    BksResult<EndToEndTestKit.Created> Outcome, ScopeMarker? Marker, Exception? ScopeFailure, BksResult<EndToEndTestKit.Created>? Decision);

/// <summary>O roteiro do pós-processamento de teste: o comportamento, o sinal de espera e o registro de cada execução.</summary>
internal sealed class PostProcessingScript
{
    private int _runs;

    public const int RefusalCode = 62902;

    public const int CancelCause = 62904;

    public PostBehavior Behavior { get; set; } = PostBehavior.Succeeds;

    /// <summary>Quando presente, o pós espera o sinal antes de seguir.</summary>
    public TaskCompletionSource? Signal { get; set; }

    /// <summary>O token que o pós cancela no comportamento <see cref="PostBehavior.CancelsToken"/>.</summary>
    public CancellationTokenSource? Cancellation { get; set; }

    public TaskCompletionSource<PostRun> Done { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>O marcador do escopo em que o executor rodou.</summary>
    public ScopeMarker? SessionMarker { get; set; }

    public int Runs => Volatile.Read(ref _runs);

    public void Started() => Interlocked.Increment(ref _runs);
}

/// <summary>O pós-processamento programável de qualquer envelope com a saída da nota, conduzido pelo roteiro.</summary>
internal sealed class ScriptedPostProcessing<TEnvelope>(PostProcessingScript script, IServiceProvider services)
    : BksPostProcessingStep<TEnvelope, EndToEndTestKit.Created>
    where TEnvelope : BksTransactionEnvelope<EndToEndTestKit.Created>
{
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(10);

    private static readonly BksError Refusal =
        new(BksErrorType.Business, BksErrorOrigin.Application, PostProcessingScript.RefusalCode, "recusa do pós-processamento");

    protected override async Task<BksResult<bool>> ProcessAsync(
        TEnvelope envelope, BksResult<EndToEndTestKit.Created> outcome, BksPendingDecision<EndToEndTestKit.Created> decision, CancellationToken ct)
    {
        script.Started();
        var (marker, failure, decided) = ((ScopeMarker?)null, (Exception?)null, (BksResult<EndToEndTestKit.Created>?)null);
        try
        {
            if (script.Signal is { } signal)
            {
                await signal.Task.WaitAsync(Patience, CancellationToken.None);
            }

            (marker, failure) = Resolve();
            (var result, decided) = await ActAsync(decision, ct);
            return result;
        }
        finally
        {
            script.Done.TrySetResult(new PostRun(outcome, marker, failure, decided));
        }
    }

    private async Task<(BksResult<bool> Result, BksResult<EndToEndTestKit.Created>? Decided)> ActAsync(
        BksPendingDecision<EndToEndTestKit.Created> decision, CancellationToken ct)
    {
        switch (script.Behavior)
        {
            case PostBehavior.Refuses:
                return (BksResult<bool>.Failure(Refusal), null);
            case PostBehavior.Throws:
                throw new InvalidOperationException("falha do pós-processamento de teste");
            case PostBehavior.TimesOut:
                throw new TaskCanceledException("tempo limite de uma chamada do pós-processamento de teste");
            case PostBehavior.CancelsToken:
                await script.Cancellation!.CancelAsync();
                ct.ThrowIfCancellationRequested();
                return (BksResult<bool>.Success(true), null);
            case PostBehavior.Cancels:
                var cause = new BksError(BksErrorType.Business, BksErrorOrigin.Application, PostProcessingScript.CancelCause, "a perna externa recusou");
                return (BksResult<bool>.Success(true), await decision.CancelAsync(cause, ct));
            case PostBehavior.Succeeds:
                return (BksResult<bool>.Success(true), null);
            default:
                return await DecideAsync(decision, ct);
        }
    }

    private async Task<(BksResult<bool> Result, BksResult<EndToEndTestKit.Created>? Decided)> DecideAsync(
        BksPendingDecision<EndToEndTestKit.Created> decision, CancellationToken ct)
    {
        var decided = await decision.ConfirmAsync(ct);
        return script.Behavior switch
        {
            PostBehavior.Confirms => (decided.IsSuccess ? BksResult<bool>.Success(true) : BksResult<bool>.Failure(decided.Errors), decided),
            PostBehavior.ConfirmsTwice => (BksResult<bool>.Success(true), await decision.ConfirmAsync(ct)),
            PostBehavior.ConfirmsThenRefuses => (BksResult<bool>.Failure(Refusal), decided),
            _ => (BksResult<bool>.Success(true), decided),
        };
    }

    private (ScopeMarker? Marker, Exception? Failure) Resolve()
    {
        try
        {
            return (services.GetRequiredService<ScopeMarker>(), null);
        }
        catch (ObjectDisposedException exception)
        {
            return (null, exception);
        }
    }
}

/// <summary>O envelope do estorno da nota: a <c>spt</c> de estorno não devolve saída, e o <c>Confirm</c> leva a mensagem vazia.</summary>
internal sealed class ReversalNoteEnvelope(BksEnvelopeSeed seed, EndToEndTestKit.NoteText input) : BksTransactionEnvelope<EndToEndTestKit.Created>(seed)
{
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { text = input.Text });

    public override BksActionMessage ToConfirmMessage(EndToEndTestKit.Created output) => BksActionMessage.From(new { });
}

/// <summary>O executor do estorno da nota que aprova a regra.</summary>
internal sealed class ApprovingReversal : BksTransactionalExecutor<ReversalNoteEnvelope, EndToEndTestKit.Created, EndToEndTestKit.Created>
{
    protected override Task<BksResult<EndToEndTestKit.Created>> ApplyRuleAsync(
        ReversalNoteEnvelope envelope, EndToEndTestKit.Created validation, CancellationToken ct) =>
        Task.FromResult(BksResult<EndToEndTestKit.Created>.Success(validation));
}
