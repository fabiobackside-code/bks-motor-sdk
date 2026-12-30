using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Pipeline;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;

namespace Bks.Engine.Domain.Services;

/// <summary>A recusa de acesso ao código, ou nula quando o autorizador libera.</summary>
internal delegate Task<IReadOnlyList<BksError>?> CodeAuthorization(int code, CancellationToken ct);

/// <summary>Confirma ou desfaz uma preparada pelas mesmas etapas da preparação. A linha fica travada da leitura ao commit.</summary>
internal sealed class DecisionService(EntryLookupService lookup)
{
    public async Task<BksResult<BksReply>> DecideAsync(
        IEngineDatabase database, BksSecret? sensitiveKey, Caller caller, Func<int, StepSet> stepsOf, BksTransactionLocator target, PreparedDecision decision,
        BksPayload payload, CodeAuthorization authorize, CancellationToken ct)
    {
        var log = await database.FindLogAsync(caller.TenantId, caller.Channel, target, ct).ConfigureAwait(false);
        if (log is null)
        {
            return Refuse(BksErrorCodes.TwoPhaseNotFound, "A transação não existe neste tenant.");
        }

        if (await authorize(log.TransactionCode, ct).ConfigureAwait(false) is { } refusal)
        {
            return BksResult<BksReply>.Failure(refusal);
        }

        if (Contrary(log.Status, log.Decision, decision) is { } contrary)
        {
            return contrary;
        }

        var steps = stepsOf(log.TransactionCode);
        var found = await lookup.FindVersionAsync(database, log.TransactionCode, log.Version, steps, ct).ConfigureAwait(false);
        if (!found.IsSuccess)
        {
            return BksResult<BksReply>.Failure(found.Errors);
        }

        if (!payload.IsObject)
        {
            return Refuse(BksErrorCodes.InputNotJson, "O corpo precisa ser um objeto JSON.");
        }

        var ready = found.Value!;
        if (ready.Entry.Input.HasSensitive && sensitiveKey is null)
        {
            return Refuse(BksErrorCodes.SensitiveKeyMissing, "A transação tem campo sensível, e o tenant não tem chave de HMAC.");
        }

        var safeInput = ready.Entry.Input.WithoutSensitive(payload.Json);
        if (PreparedFields.Changed(log.Input, safeInput) is { } field)
        {
            return BksResult<BksReply>.Failure(BksError.Engine(
                BksErrorCodes.TwoPhaseConflict, "O campo foi preenchido na preparação e não pode mudar na decisão.", field));
        }

        var phase = decision == PreparedDecision.Confirm ? BksPhase.Confirm : BksPhase.Undo;
        var context = caller.Context(log.TransactionCode, ready.Entry.Tag, log.Version, phase, log.IdempotencyKey, log.AuthorizationCode);
        var input = await InputSteps.RunAsync(ready.Entry, context, steps, payload, ct).ConfigureAwait(false);
        if (input.Errors.Count > 0)
        {
            return BksResult<BksReply>.Failure(input.Errors);
        }

        var digest = sensitiveKey is null ? null : SensitiveDigest.Compute(ready.Entry.Input, payload.Json, sensitiveKey, context, decision);
        var (result, applied) = TemplateCall.Fits(ready, steps)
            ? await RunAsync(database, ready, input.Context, decision, safeInput, digest, ct).ConfigureAwait(false)
            : await ApplyAsync(database, ready, steps, input.Context, decision, new(safeInput, digest), ct).ConfigureAwait(false);
        return applied ? BksResult<BksReply>.Success(await PostProcessing.RunAsync(steps, input.Context, result.Value!, ct).ConfigureAwait(false)) : result;
    }

    /// <summary>Uma CALL trava a preparada, roda a ação e conclui. O verdadeiro diz que esta chamada decidiu.</summary>
    private static async Task<(BksResult<BksReply> Result, bool Applied)> RunAsync(
        IEngineDatabase database, ReadyEntry ready, BksStepContext context, PreparedDecision decision, string safeInput, string? digest, CancellationToken ct)
    {
        var flow = decision == PreparedDecision.Confirm ? TransactionFlow.Confirm : TransactionFlow.Undo;
        var (reply, state) = await TemplateCall.RunAsync(database, ready, context, flow, safeInput, completedInput: null, digest, ct).ConfigureAwait(false);
        return state.Outcome switch
        {
            "NotFound" => (Refuse(BksErrorCodes.TwoPhaseNotFound, "A transação não existe neste tenant."), false),
            "NotPrepared" => (Refuse(BksErrorCodes.TwoPhaseNotPrepared, "A transação não está preparada."), false),
            "AlreadyDecided" when state.Status == "Succeeded" => (Refuse(BksErrorCodes.TwoPhaseAlreadyConfirmed, "A transação já foi confirmada; use o estorno."), false),
            "AlreadyDecided" => (Refuse(BksErrorCodes.TwoPhaseAlreadyUndone, "A transação já foi desfeita."), false),
            "Conflict" => (Refuse(BksErrorCodes.TwoPhaseConflict, "A decisão já foi tomada com outra entrada ou por outro usuário."), false),
            "Replay" when state.Status is not null => (TemplateCall.Answer(reply, state, isReplay: true), false),
            "Done" when state.Status is not null => Decided(TemplateCall.Answer(reply, state, isReplay: false)),
            _ => (TemplateCall.StateMissing(ready), false),
        };
    }

    private static (BksResult<BksReply> Result, bool Applied) Decided(BksResult<BksReply> answer) => (answer, answer.IsSuccess);

    /// <summary>O verdadeiro diz que esta chamada decidiu, e o pós-processamento roda.</summary>
    private static async Task<(BksResult<BksReply> Result, bool Applied)> ApplyAsync(
        IEngineDatabase database, ReadyEntry ready, StepSet steps, BksStepContext context, PreparedDecision decision, DecisionInput input, CancellationToken ct)
    {
        var code = context.Transaction.AuthorizationCode!.Value;
        var transaction = await database.BeginAsync(ct).ConfigureAwait(false);
        await using (transaction.ConfigureAwait(false))
        {
            var locked = await transaction.LockAsync(context.Transaction, input, ready.Entry.TimeoutSeconds, ct).ConfigureAwait(false);
            if (Settled(locked, decision, code) is { } settled)
            {
                return (settled, false);
            }

            var output = await ProcessingService.RunAsync(transaction, ready, steps, context, ct).ConfigureAwait(false);
            if (!output.IsSuccess)
            {
                return (BksResult<BksReply>.Failure(output.Errors), false);
            }

            var safeOutput = ready.Entry.Output.WithoutSensitive(output.Value!.Json);
            await transaction.ConcludeAsync(context.Transaction, decision, input, safeOutput, ready.Entry.TimeoutSeconds, ct).ConfigureAwait(false);
            await transaction.CommitAsync().ConfigureAwait(false);
            return (BksResult<BksReply>.Success(new(output.Value, code, isReplay: false, StatusOf(decision))), true);
        }
    }

    /// <summary>A recusa que não depende da entrada: a transação não é preparada, ou já teve a decisão contrária.</summary>
    private static BksResult<BksReply>? Contrary(string? status, string? decided, PreparedDecision asked) => (status, decided) switch
    {
        ("Prepared", _) => null,
        (_, null) => Refuse(BksErrorCodes.TwoPhaseNotPrepared, "A transação não está preparada."),
        (_, var taken) when taken == asked.ToString() => null,
        ("Succeeded", _) => Refuse(BksErrorCodes.TwoPhaseAlreadyConfirmed, "A transação já foi confirmada; use o estorno."),
        _ => Refuse(BksErrorCodes.TwoPhaseAlreadyUndone, "A transação já foi desfeita."),
    };

    /// <summary>Nulo quando a preparada ainda está aberta. Com a mesma decisão já tomada, o reenvio ou o conflito.</summary>
    private static BksResult<BksReply>? Settled(Locked locked, PreparedDecision asked, long code)
    {
        var contrary = Contrary(locked.Status, locked.Decision, asked);
        if (contrary is not null || locked.Status == "Prepared")
        {
            return contrary;
        }

        return locked.SameInput
            ? BksResult<BksReply>.Success(new(BksPayload.Parse(locked.DecisionOutput ?? "{}"), code, isReplay: true, StatusOf(asked)))
            : Refuse(BksErrorCodes.TwoPhaseConflict, "A decisão já foi tomada com outra entrada ou por outro usuário.");
    }

    private static BksTransactionStatus StatusOf(PreparedDecision decision) =>
        decision == PreparedDecision.Confirm ? BksTransactionStatus.Succeeded : BksTransactionStatus.Undone;

    private static BksResult<BksReply> Refuse(int code, string message) =>
        BksResult<BksReply>.Failure(BksError.Engine(code, message));
}
