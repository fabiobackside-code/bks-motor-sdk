using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>A decisão sobre a pendente: registro, autorização, catálogo, leitura do log, cabeçalho, aceitação, reidratação e action.</summary>
internal sealed class DecisionExecution(CompleteExecution core, ITransactionLogReader log)
{
    public async Task<BksResult<TOut>> DecideAsync<TOut>(ExecutionRequest<BksTransactionKey> request, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var activity = OperationTelemetry.Start(
            TransactionTelemetry.OperationOf(request.Mode), request.Code, core.Registry.Find(request.Code) is not null, request.Identity.Channel);
        var admitted = Admit<TOut>(request.Code);
        if (!admitted.IsSuccess)
        {
            return core.Report(activity, BksResult<TOut>.Failure(admitted.Errors));
        }

        try
        {
            return core.Report(activity, await RunAsync(request, admitted.Value!, ct).ConfigureAwait(false));
        }
        catch (Exception exception) when (CallCancellation.IsFailure(exception, ct))
        {
            TransactionTelemetry.TagException(exception);
            return core.Report(activity, BksResult<TOut>.Failure(TransactionErrors.Unexpected()));
        }
        finally
        {
            core.Mark.Exit();
        }
    }

    private BksResult<Admission<TOut>> Admit<TOut>(string code)
    {
        var registration = core.Registry.Find(code);
        if (registration is null)
        {
            return BksResult<Admission<TOut>>.Failure(TransactionErrors.NotRegistered(code));
        }

        if (registration is not IDecisionBinding<TOut> binding || registration.OutputType != typeof(TOut))
        {
            return BksResult<Admission<TOut>>.Failure(TransactionErrors.TypesMismatch(code));
        }

        return core.Mark.TryEnter()
            ? BksResult<Admission<TOut>>.Success(new Admission<TOut>(registration.ExecutorType, binding, registration.Steps))
            : BksResult<Admission<TOut>>.Failure(TransactionErrors.ConcurrentUse());
    }

    private async Task<BksResult<TOut>> RunAsync<TOut>(ExecutionRequest<BksTransactionKey> request, Admission<TOut> admission, CancellationToken ct)
    {
        var row = await core.AuthorizeAndReadCatalogAsync(request, ct).ConfigureAwait(false);
        if (!row.IsSuccess)
        {
            return BksResult<TOut>.Failure(row.Errors);
        }

        var context = core.ContextOf(request, row.Value!);
        var read = await log.ReadAsync(context.TenantId!, request.Input.TransactionSeqLogId, ct).ConfigureAwait(false);
        if (!read.IsSuccess)
        {
            return BksResult<TOut>.Failure(read.Errors);
        }

        if (DecisionRules.Refusal(request, read.Value) is { } refused)
        {
            return BksResult<TOut>.Failure(refused);
        }

        var pending = read.Value!;
        var verdict = DecisionRules.Accept(request.Mode, pending);
        return verdict == Verdict.Decide
            ? await ActAsync(admission, new Decided(context, row.Value!, pending), ct).ConfigureAwait(false)
            : DecisionRules.Answer<TOut>(verdict, request.Mode, pending);
    }

    private async Task<BksResult<TOut>> ActAsync<TOut>(Admission<TOut> admission, Decided decided, CancellationToken ct)
    {
        var (context, row, pending) = (decided.Context, decided.Row, decided.Pending);
        using var step = PipelineStep.Open(BksDiagnostics.Step40SpanName, context.TransactionCode);
        var recorded = DecisionRules.RecordedOf(pending);
        var envelope = admission.Binding.Rehydrate(new BksEnvelopeSeed(context, context.TransactionCode!), recorded);
        if (envelope is null)
        {
            return step.Close(BksResult<TOut>.Failure(TransactionErrors.RehydrationNull(context.TransactionCode!)));
        }

        var executed = DecisionRules.OutputOf<TOut>(DecisionRules.Part(pending.InfoExecute, "output"));
        if (!executed.IsSuccess)
        {
            return step.Close(executed);
        }

        var gateway = new ActionGateway(context, row, core.Ports.Runner, core.Contract, core.Ports.Keys);
        gateway.Resume(pending.TransactionSeqLogId);
        var executor = core.Ports.ExecutorOf(admission.ExecutorType);
        var result = await admission.Binding.DecideAsync(
            executor, envelope, executed.Value!, gateway.Decision, TransactionErrors.CancelledByDecision(), gateway, ct).ConfigureAwait(false);
        var outcome = step.Close(result with { TransactionSeqLogId = pending.TransactionSeqLogId });
        step.Dispose();
        var target = new PostTarget<TOut>(admission.Binding, executor, envelope, gateway);
        return await PostProcessing.RunAsync(core.Ports, admission.Steps, target, outcome, ct).ConfigureAwait(false);
    }

    private sealed record Admission<TOut>(Type ExecutorType, IDecisionBinding<TOut> Binding, TransactionSteps Steps);

    private sealed record Decided(BksTransactionContext Context, CatalogEntry Row, RecordedTransaction Pending);
}

/// <summary>O que a tabela de aceitação manda fazer com a pendente.</summary>
internal enum Verdict
{
    Decide,
    Replay,
    NotPending,
    ConfirmOfCancelled,
    CancelOfReversed,
}

/// <summary>As regras puras da decisão: a recusa, o cabeçalho, a tabela de aceitação e o reenvio do desfecho.</summary>
internal static class DecisionRules
{
    /// <summary>A recusa antes da tabela: a pendente ausente, de outro código, ou o cabeçalho diferente.</summary>
    public static BksError? Refusal(ExecutionRequest<BksTransactionKey> request, RecordedTransaction? pending)
    {
        var id = request.Input.TransactionSeqLogId;
        if (pending is null || pending.TransactionCode != request.Code)
        {
            return TransactionErrors.NoPending(id);
        }

        return MismatchOf(request, pending) is { } field ? TransactionErrors.HeaderMismatch(id, field) : null;
    }

    public static Verdict Accept(BksExecutionMode mode, RecordedTransaction pending)
    {
        var confirm = mode == BksExecutionMode.ConfirmPending;
        return (pending.Confirmed, pending.Reversed) switch
        {
            (false, false) => Verdict.Decide,
            (true, false) => confirm ? Verdict.Replay : Verdict.NotPending,
            (false, true) => confirm ? Verdict.ConfirmOfCancelled : Verdict.Replay,
            _ => confirm ? Verdict.NotPending : Verdict.CancelOfReversed,
        };
    }

    /// <summary>A resposta sem chamar a <c>spt</c>: o reenvio do desfecho ou a recusa da tabela.</summary>
    public static BksResult<TOut> Answer<TOut>(Verdict verdict, BksExecutionMode mode, RecordedTransaction pending)
    {
        var id = pending.TransactionSeqLogId;
        var answer = verdict switch
        {
            Verdict.NotPending => BksResult<TOut>.Failure(TransactionErrors.NoPending(id)),
            Verdict.ConfirmOfCancelled => BksResult<TOut>.Failure(TransactionErrors.ConfirmOfCancelled(id)),
            Verdict.CancelOfReversed => BksResult<TOut>.Failure(TransactionErrors.CancelOfReversed(id, pending.ReversalTransactionId)),
            _ => Replay<TOut>(mode, pending),
        };
        return answer with { TransactionSeqLogId = id };
    }

    public static BksRecordedExecution RecordedOf(RecordedTransaction pending) =>
        new(Part(pending.InfoExecute, "input") ?? "null", Part(pending.InfoExecute, "output"));

    /// <summary>A saída gravada no tipo da transação; fora dele, <c>50106</c>.</summary>
    public static BksResult<TOut> OutputOf<TOut>(string? output)
    {
        try
        {
            return BksResult<TOut>.Success(output is null ? default! : JsonSerializer.Deserialize<TOut>(output, EngineJson.Web)!);
        }
        catch (JsonException)
        {
            return BksResult<TOut>.Failure(TransactionErrors.ReplyOutOfContract("saída gravada no log fora do tipo da transação"));
        }
    }

    /// <summary>A parte <c>input</c> ou <c>output</c> de um <c>info_*</c> do log, como texto JSON; nula sem ela.</summary>
    public static string? Part(string? info, string name)
    {
        if (info is null)
        {
            return null;
        }

        using var document = JsonDocument.Parse(info);
        return document.RootElement.TryGetProperty(name, out var part) && part.ValueKind != JsonValueKind.Null ? part.GetRawText() : null;
    }

    private static BksResult<TOut> Replay<TOut>(BksExecutionMode mode, RecordedTransaction pending)
    {
        var confirm = mode == BksExecutionMode.ConfirmPending;
        var output = Part(confirm ? pending.InfoConfirm : pending.InfoCancel, "output") ?? Part(pending.InfoExecute, "output");
        return output is null && !confirm && !CancelledByDecision(pending)
            ? BksResult<TOut>.Failure(TransactionErrors.NotExecuted())
            : OutputOf<TOut>(output);
    }

    // O cancelamento pedido pelo consumidor é sucesso também no reenvio; o da compensação já respondeu falha.
    private static bool CancelledByDecision(RecordedTransaction pending)
    {
        if (Part(pending.InfoCancel, "input") is not { } input)
        {
            return false;
        }

        using var document = JsonDocument.Parse(input);
        return document.RootElement.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object
            && error.TryGetProperty("code", out var code) && code.TryGetInt32(out var value)
            && value == BksErrorCodes.CancelledByDecision;
    }

    private static string? MismatchOf(ExecutionRequest<BksTransactionKey> request, RecordedTransaction pending)
    {
        if (request.Identity.Subject != pending.UserId)
        {
            return "UserId";
        }

        if (request.Header.DeviceId != pending.DeviceId)
        {
            return "DeviceId";
        }

        if ((request.Identity.Channel ?? string.Empty) != pending.Channel)
        {
            return "Channel";
        }

        if (request.IdempotencyKey != pending.IdempotencyKey)
        {
            return "IdempotencyKey";
        }

        return pending.ApproverId is not null && request.Identity.ApproverId != pending.ApproverId ? "ApproverId" : null;
    }
}
