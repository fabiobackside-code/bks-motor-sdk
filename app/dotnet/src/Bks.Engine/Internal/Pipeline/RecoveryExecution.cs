using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>A recuperação, que só lê, e o encerramento da execução desconhecida: registro, uso concorrente, autorização, catálogo e leitura.</summary>
internal sealed class RecoveryExecution(CompleteExecution core, ITransactionLogReader log)
{
    /// <summary>Recupera a transação pelo NSU e pelo código.</summary>
    public Task<BksResult<BksTransactionState>> RecoverAsync(ExecutionRequest<BksTransactionKey> request, CancellationToken ct) =>
        RunGuardedAsync(request, new Lookup(request.Input.TransactionSeqLogId, null), ct);

    /// <summary>Recupera a transação pela chave de idempotência e pelo código.</summary>
    public Task<BksResult<BksTransactionState>> RecoverByKeyAsync(ExecutionRequest<string> request, CancellationToken ct) =>
        RunGuardedAsync(request, new Lookup(null, request.Input), ct);

    /// <summary>Encerra a execução desconhecida da chave e devolve o estado relido depois da conclusão.</summary>
    public Task<BksResult<BksTransactionState>> CloseUnknownAsync(ExecutionRequest<string> request, CancellationToken ct) =>
        RunGuardedAsync(request, new Lookup(null, request.Input, true), ct);

    private async Task<BksResult<BksTransactionState>> RunGuardedAsync<TIn>(ExecutionRequest<TIn> request, Lookup lookup, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        using var activity = OperationTelemetry.Start(
            lookup.Close ? BksDiagnostics.OperationClose : BksDiagnostics.OperationRecover,
            request.Code, core.Registry.Find(request.Code) is not null, request.Identity.Channel);
        var admitted = Admit(request.Code);
        if (!admitted.IsSuccess)
        {
            return core.Report(activity, BksResult<BksTransactionState>.Failure(admitted.Errors));
        }

        try
        {
            return core.Report(activity, await RunAsync(request, lookup, ct).ConfigureAwait(false));
        }
        catch (Exception exception) when (CallCancellation.IsFailure(exception, ct))
        {
            TransactionTelemetry.TagException(exception);
            return core.Report(activity, BksResult<BksTransactionState>.Failure(TransactionErrors.Unexpected()));
        }
        finally
        {
            core.Mark.Exit();
        }
    }

    private BksResult<bool> Admit(string code)
    {
        if (core.Registry.Find(code) is null)
        {
            return BksResult<bool>.Failure(TransactionErrors.NotRegistered(code));
        }

        return core.Mark.TryEnter() ? BksResult<bool>.Success(true) : BksResult<bool>.Failure(TransactionErrors.ConcurrentUse());
    }

    private async Task<BksResult<BksTransactionState>> RunAsync<TIn>(ExecutionRequest<TIn> request, Lookup lookup, CancellationToken ct)
    {
        var row = await core.AuthorizeAndReadLoggedCatalogAsync(request, ct).ConfigureAwait(false);
        if (!row.IsSuccess)
        {
            return BksResult<BksTransactionState>.Failure(row.Errors);
        }

        var tenant = core.ContextOf(request, row.Value!).TenantId!;
        var target = new ReadOf(tenant, request.Code, request.Identity.Channel);
        if (lookup.Close)
        {
            return await CloseAsync(request, new Closing(row.Value!, target), ct).ConfigureAwait(false);
        }

        var read = await ReadAsync(target, lookup, ct).ConfigureAwait(false);
        return read.IsSuccess
            ? BksResult<BksTransactionState>.Success(RecoveryRules.StateOf(read.Value!, row.Value!.TimeoutSeconds, request.Identity.Channel))
            : BksResult<BksTransactionState>.Failure(read.Errors);
    }

    private async Task<BksResult<BksTransactionState>> CloseAsync<TIn>(ExecutionRequest<TIn> request, Closing closing, CancellationToken ct)
    {
        var idempotencyKey = request.IdempotencyKey;
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BksResult<BksTransactionState>.Failure(TransactionErrors.KeyRequired(request.Code));
        }

        var found = await ReadByKeyAsync(closing.Target, idempotencyKey, ct).ConfigureAwait(false);
        if (!found.IsSuccess)
        {
            return BksResult<BksTransactionState>.Failure(found.Errors);
        }

        var state = RecoveryRules.StateOf(found.Value!, closing.Row.TimeoutSeconds, closing.Target.Channel);
        var refusal = RecoveryRules.CloseRefusal(request.Identity.Subject, request.Header.DeviceId, found.Value!, state.Status);
        var context = core.ContextOf(request, closing.Row) with { IdempotencyKey = idempotencyKey };
        return refusal is null
            ? await ConcludeAsync(context, closing, ct).ConfigureAwait(false)
            : BksResult<BksTransactionState>.Failure(refusal);
    }

    private async Task<BksResult<BksTransactionState>> ConcludeAsync(BksTransactionContext context, Closing closing, CancellationToken ct)
    {
        var concluded = await core.Ports.Keys.CloseUnloggedAsync(context, TransactionErrors.ExecutionClosed(), ct).ConfigureAwait(false);
        var after = await ReadByKeyAsync(closing.Target, context.IdempotencyKey!, ct).ConfigureAwait(false);
        if (!after.IsSuccess)
        {
            return BksResult<BksTransactionState>.Failure(after.Errors);
        }

        var state = RecoveryRules.StateOf(after.Value!, closing.Row.TimeoutSeconds, closing.Target.Channel);
        if (concluded is { IsSuccess: true, Value: 1 } && IsClosed(state))
        {
            return BksResult<BksTransactionState>.Success(state);
        }

        return !concluded.IsSuccess && state.Status == BksStatus.ExecutionUnknown
            ? BksResult<BksTransactionState>.Failure(concluded.Errors)
            : BksResult<BksTransactionState>.Failure(TransactionErrors.CloseRequiresUnknownExecution(state.Status));
    }

    private static bool IsClosed(BksTransactionState state) =>
        state.Status == BksStatus.Cancelled && state.Steps.Count > 0 && state.Steps[^1].Code == BksErrorCodes.ExecutionClosed;

    private Task<BksResult<Reading>> ReadAsync(ReadOf read, Lookup lookup, CancellationToken ct) =>
        lookup.TransactionSeqLogId is { } id ? ReadByIdAsync(read, id, ct) : ReadByKeyAsync(read, lookup.Key!, ct);

    private async Task<BksResult<Reading>> ReadByIdAsync(ReadOf read, long id, CancellationToken ct)
    {
        var found = await log.ReadAsync(read.Tenant, id, ct).ConfigureAwait(false);
        if (!found.IsSuccess)
        {
            return BksResult<Reading>.Failure(found.Errors);
        }

        return found.Value is { } line && line.TransactionCode == read.Code
            ? await WithTrailAsync(read, new Reading(line, null, []), line.Channel, ct).ConfigureAwait(false)
            : BksResult<Reading>.Failure(TransactionErrors.TransactionNotFound(id.ToString()));
    }

    private async Task<BksResult<Reading>> ReadByKeyAsync(ReadOf read, string key, CancellationToken ct)
    {
        var found = await log.ReadByKeyAsync(read.Tenant, read.Channel, key, ct).ConfigureAwait(false);
        if (!found.IsSuccess)
        {
            return BksResult<Reading>.Failure(found.Errors);
        }

        var (line, state) = (found.Value!.Log, found.Value.Key);
        return RecoveryRules.Answers(line, state, read.Code)
            ? await WithTrailAsync(read, new Reading(line, state, [], key), line?.Channel ?? read.Channel, ct).ConfigureAwait(false)
            : BksResult<Reading>.Failure(TransactionErrors.TransactionNotFound("chave"));
    }

    private async Task<BksResult<Reading>> WithTrailAsync(ReadOf read, Reading reading, string? channel, CancellationToken ct)
    {
        var key = reading.IdempotencyKey ?? reading.Log?.IdempotencyKey;
        if (key is null)
        {
            return BksResult<Reading>.Success(reading);
        }

        var trail = await log.ReadTrailAsync(read.Tenant, channel, key, ct).ConfigureAwait(false);
        return trail.IsSuccess ? BksResult<Reading>.Success(reading with { Trail = trail.Value! }) : BksResult<Reading>.Failure(trail.Errors);
    }

    private sealed record Lookup(long? TransactionSeqLogId, string? Key, bool Close = false);

    private sealed record Closing(CatalogEntry Row, ReadOf Target);

    private sealed record ReadOf(string Tenant, string Code, string? Channel);
}

/// <summary>O que a leitura reuniu de uma transação: a linha do log, a chave e a trilha.</summary>
internal sealed record Reading(RecordedTransaction? Log, KeyState? Key, IReadOnlyList<KeyStep> Trail, string? IdempotencyKey = null);

/// <summary>As regras puras da recuperação: a quem a leitura responde, o estado apurado, as actions permitidas e o cabeçalho.</summary>
internal static class RecoveryRules
{
    private const int KeyPending = 1;
    private const int KeyFailed = 3;

    /// <summary>Verdadeiro quando a leitura pela chave achou uma transação do código: a linha do log ou a chave sem linha, em andamento ou com erro.</summary>
    public static bool Answers(RecordedTransaction? line, KeyState? key, string code) =>
        line is not null
            ? line.TransactionCode == code
            : key is { TransactionCode: { } keyCode, Status: KeyPending or KeyFailed } && keyCode == code;

    public static BksTransactionState StateOf(Reading reading, int timeoutSeconds, string? channel)
    {
        var steps = reading.Trail.Select(StepOf).ToList();
        if (reading.Log is { } line)
        {
            return StateOf(line, StatusOf(line, reading.Trail), steps);
        }

        var key = reading.Key!;
        return StateOf(key, StatusOf(key, timeoutSeconds), steps, new KeyHeader(channel, reading.IdempotencyKey));
    }

    /// <summary>O estado da linha do log, pela tabela do log e da trilha.</summary>
    public static BksStatus StatusOf(RecordedTransaction line, IReadOnlyList<KeyStep> trail) => (line.Confirmed, line.Reversed) switch
    {
        (false, false) => trail.Count > 0 && FailedCancel(trail[^1]) ? BksStatus.CompensationFailed : BksStatus.Executed,
        (true, false) => trail.Count > 0 && FailedCancel(trail[^1]) ? BksStatus.CompensationFailed : BksStatus.Confirmed,
        (false, true) => BksStatus.Cancelled,
        _ => BksStatus.Reversed,
    };

    /// <summary>O estado da chave sem linha no log, pelo tempo limite do código; tempo limite zero é sem limite.</summary>
    public static BksStatus StatusOf(KeyState key, int timeoutSeconds)
    {
        if (key.Status == KeyFailed)
        {
            return BksStatus.Cancelled;
        }

        return timeoutSeconds > 0 && key.AgeSeconds > timeoutSeconds ? BksStatus.ExecutionUnknown : BksStatus.Executing;
    }

    /// <summary>A recusa do encerramento: o usuário ou o dispositivo da sessão diferente do da chave, nessa ordem, ou o estado que não é o desconhecido.</summary>
    public static BksError? CloseRefusal(string user, string device, Reading reading, BksStatus status)
    {
        var (openedBy, openedOn) = reading.Key is { } opened ? (opened.UserId, opened.DeviceId) : (reading.Log?.UserId, reading.Log?.DeviceId);
        if (user != openedBy)
        {
            return TransactionErrors.CloseHeaderMismatch("UserId");
        }

        if (device != openedOn)
        {
            return TransactionErrors.CloseHeaderMismatch("DeviceId");
        }

        return status == BksStatus.ExecutionUnknown ? null : TransactionErrors.CloseRequiresUnknownExecution(status);
    }

    /// <summary>As actions que o estado permite, só pelo estado.</summary>
    public static IReadOnlyList<BksAllowedAction> ActionsOf(BksStatus status) => status switch
    {
        BksStatus.Executed => [BksAllowedAction.Confirm, BksAllowedAction.Cancel],
        BksStatus.Confirmed => [BksAllowedAction.Reverse],
        BksStatus.ExecutionUnknown => [BksAllowedAction.Close],
        _ => [],
    };

    private sealed record KeyHeader(string? Channel, string? IdempotencyKey);

    private static bool FailedCancel(KeyStep step) => step.Action == BksAction.Cancel && step.Code == BksErrorCodes.CompensationFailed;

    private static BksTransactionStep StepOf(KeyStep step) => new()
    {
        Action = step.Action,
        KeyStatus = step.Status,
        Code = step.Code,
        Message = step.Message,
        At = step.At,
    };

    private static BksTransactionState StateOf(RecordedTransaction line, BksStatus status, List<BksTransactionStep> steps) => new()
    {
        TransactionSeqLogId = line.TransactionSeqLogId,
        TransactionCode = line.TransactionCode,
        Status = status,
        Header = new BksExecutionHeader
        {
            UserId = line.UserId,
            DeviceId = line.DeviceId,
            ApproverId = line.ApproverId,
            Channel = string.IsNullOrEmpty(line.Channel) ? null : line.Channel,
            IdempotencyKey = line.IdempotencyKey,
        },
        CreatedAt = line.CreatedAt,
        CompletedAt = line.CompletedAt,
        ReferenceDate = line.ReferenceDate,
        ReversalTransactionId = line.ReversalTransactionId,
        ReversalOf = line.ReversalOf,
        Recorded = DecisionRules.RecordedOf(line),
        Steps = steps,
        AllowedActions = ActionsOf(status),
    };

    private static BksTransactionState StateOf(KeyState key, BksStatus status, List<BksTransactionStep> steps, KeyHeader header) => new()
    {
        TransactionCode = key.TransactionCode!,
        Status = status,
        Header = new BksExecutionHeader
        {
            UserId = key.UserId ?? string.Empty,
            DeviceId = key.DeviceId ?? string.Empty,
            Channel = string.IsNullOrEmpty(header.Channel) ? null : header.Channel,
            IdempotencyKey = header.IdempotencyKey,
        },
        CreatedAt = steps.Count > 0 ? steps[0].At : DateTimeOffset.UtcNow - TimeSpan.FromSeconds(key.AgeSeconds),
        Steps = steps,
        AllowedActions = ActionsOf(status),
    };
}
