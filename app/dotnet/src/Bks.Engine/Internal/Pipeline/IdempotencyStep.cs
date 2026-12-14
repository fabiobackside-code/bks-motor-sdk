using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>A etapa <c>[20]</c>: consulta o cache e a chave, pede o estado 1 ou devolve a resposta da chamada anterior.</summary>
internal sealed class IdempotencyStep(IIdempotencyStore keys, IdempotencyCacheProbe? cache = null)
{
    private const int Absent = 0;
    private const int Succeeded = 1;
    private const int Failed = 2;
    private const int Awaiting = 4;

    /// <summary>Nulo quando a chamada segue para o executor; senão, a resposta que encerra a chamada.</summary>
    public async Task<BksResult<TOut>?> ClaimAsync<TOut>(BksTransactionContext context, CancellationToken ct)
    {
        using var step = PipelineStep.Open(BksDiagnostics.Step20SpanName, context.TransactionCode);
        using var activity = TransactionTelemetry.StartKeyCheck(context.IdempotencyKey);
        var (answer, outcome) = await DecideAsync<TOut>(context, activity, ct).ConfigureAwait(false);
        if (outcome is not null)
        {
            activity?.SetTag(BksDiagnostics.IdempotencyOutcomeTag, outcome);
            EngineMetrics.CountKey(outcome);
        }

        if (answer is { IsSuccess: false })
        {
            TransactionTelemetry.MarkFailure(activity);
        }

        return answer is null ? Proceed<TOut>(step) : step.Close(answer);
    }

    /// <summary>Grava a chave em 4 depois do <c>Execute</c> pendente; a falha vai ao span da chave, sem a mensagem, e não muda o resultado.</summary>
    public async Task AwaitDecisionAsync(BksTransactionContext context, long transactionId, string? rawData, CancellationToken ct)
    {
        using var activity = TransactionTelemetry.StartKeyCheck(context.IdempotencyKey);
        try
        {
            var written = await keys.AwaitDecisionAsync(context, transactionId, rawData, ct).ConfigureAwait(false);
            if (!written.IsSuccess)
            {
                TransactionTelemetry.RecordFailure(activity, written.Errors);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            TransactionTelemetry.RecordException(activity, exception);
        }
    }

    /// <summary>Conclui a chave em 3 com o erro da falha antes do commit do <c>Execute</c>.</summary>
    public Task<BksResult<int>> FailAsync(BksTransactionContext context, BksError error, CancellationToken ct) =>
        keys.FailAsync(context, error, ct);

    /// <summary>Conclui em 3 a chave sem linha no log, só se ela segue em 1; devolve 0 quando recusa.</summary>
    public Task<BksResult<int>> CloseUnloggedAsync(BksTransactionContext context, BksError error, CancellationToken ct) =>
        keys.CloseUnloggedAsync(context, error, ct);

    /// <summary>Grava na trilha o <c>Cancel</c> que falhou, sem mudar a chave; a falha vai ao span da chave, sem a mensagem, e não muda o resultado.</summary>
    public async Task RecordFailedCancelAsync(BksTransactionContext context, BksError error, CancellationToken ct)
    {
        using var activity = TransactionTelemetry.StartKeyCheck(context.IdempotencyKey);
        try
        {
            var written = await keys.RecordAttemptAsync(context, BksAction.Cancel, error, ct).ConfigureAwait(false);
            if (!written.IsSuccess)
            {
                TransactionTelemetry.RecordFailure(activity, written.Errors);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            TransactionTelemetry.RecordException(activity, exception);
        }
    }

    private async Task<Claim<TOut>> DecideAsync<TOut>(BksTransactionContext context, Activity? activity, CancellationToken ct)
    {
        if (cache is not null)
        {
            var cached = await cache.FindAsync(context, activity, ct).ConfigureAwait(false);
            if (!cached.IsSuccess)
            {
                return new(BksResult<TOut>.Failure(cached.Errors), null);
            }

            if (cached.Value is { } entry)
            {
                activity?.SetTag(BksDiagnostics.IdempotencyReplayTag, true);
                return new(KeyReplay.Of<TOut>(entry), BksDiagnostics.IdempotencyOutcomeReplayed);
            }
        }

        return await ReadKeyAsync<TOut>(context, activity, ct).ConfigureAwait(false);
    }

    private async Task<Claim<TOut>> ReadKeyAsync<TOut>(BksTransactionContext context, Activity? activity, CancellationToken ct)
    {
        var read = await keys.ReadAsync(context, ct).ConfigureAwait(false);
        if (!read.IsSuccess)
        {
            return new(BksResult<TOut>.Failure(read.Errors), null);
        }

        var found = read.Value!;
        if (found.Outcome == Absent)
        {
            return await RequestAsync<TOut>(context, ct).ConfigureAwait(false);
        }

        if (!string.Equals(found.TransactionCode, context.TransactionCode, StringComparison.Ordinal))
        {
            return new(BksResult<TOut>.Failure(TransactionErrors.KeyAlreadyUsed(context.TransactionCode)), BksDiagnostics.IdempotencyOutcomeKeyConflict);
        }

        if (found.Outcome is Succeeded or Failed or Awaiting)
        {
            activity?.SetTag(BksDiagnostics.IdempotencyReplayTag, true);
            return new(KeyReplay.Of<TOut>(found), BksDiagnostics.IdempotencyOutcomeReplayed);
        }

        return new(BksResult<TOut>.Failure(TransactionErrors.ExecutionInProgress(context.TransactionCode)), BksDiagnostics.IdempotencyOutcomeInProgress);
    }

    private static BksResult<TOut>? Proceed<TOut>(PipelineStep step)
    {
        step.Close(BksResult<bool>.Success(true));
        return null;
    }

    private async Task<Claim<TOut>> RequestAsync<TOut>(BksTransactionContext context, CancellationToken ct)
    {
        var rows = await keys.RequestAsync(context, ct).ConfigureAwait(false);
        if (!rows.IsSuccess)
        {
            return new(BksResult<TOut>.Failure(rows.Errors), null);
        }

        return rows.Value == 0
            ? new(BksResult<TOut>.Failure(TransactionErrors.KeyAlreadyUsed(context.TransactionCode)), BksDiagnostics.IdempotencyOutcomeKeyConflict)
            : new(null, BksDiagnostics.IdempotencyOutcomeRegistered);
    }

    /// <summary>A resposta que encerra a chamada, nula quando ela segue, e o desfecho da chave, nulo quando a consulta falhou.</summary>
    private sealed record Claim<TOut>(BksResult<TOut>? Answer, string? Outcome);
}
