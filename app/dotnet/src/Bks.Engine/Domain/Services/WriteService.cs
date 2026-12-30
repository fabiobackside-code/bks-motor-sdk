using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Contracts;
using Bks.Engine.Domain.Core.Pipeline;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;

namespace Bks.Engine.Domain.Services;

/// <summary>A gravação: fase única, preparação de duas fases, estorno ou só a validação, numa CALL só que grava o estado e comita.</summary>
internal sealed class WriteService(EntryLookupService lookup)
{
    public Task<BksResult<BksReply>> ExecuteAsync(
        IEngineDatabase database, BksSecret? sensitiveKey, Caller caller, StepSet steps, int code, BksPayload payload, string idempotencyKey,
        long? reversesAuthorizationCode, CancellationToken ct) =>
        WriteAsync(new(database, sensitiveKey, caller, steps, code, payload, idempotencyKey, reversesAuthorizationCode, TransactionFlow.Single), ct);

    /// <summary>Roda Validate e Prepare: a transação de duas fases fica preparada, à espera da decisão.</summary>
    public Task<BksResult<BksReply>> PrepareAsync(
        IEngineDatabase database, BksSecret? sensitiveKey, Caller caller, StepSet steps, int code, BksPayload payload, string idempotencyKey, CancellationToken ct) =>
        WriteAsync(new(database, sensitiveKey, caller, steps, code, payload, idempotencyKey, ReversesAuthorizationCode: null, TransactionFlow.Prepare), ct);

    /// <summary>Roda só a ação Validate da procedure, em somente leitura: sem chave, sem log e sem o pós-processamento.</summary>
    public Task<BksResult<BksReply>> ValidateAsync(
        IEngineDatabase database, BksSecret? sensitiveKey, Caller caller, StepSet steps, int code, BksPayload payload, CancellationToken ct) =>
        WriteAsync(new(database, sensitiveKey, caller, steps, code, payload, IdempotencyKey: null, ReversesAuthorizationCode: null, TransactionFlow.Validate), ct);

    private async Task<BksResult<BksReply>> WriteAsync(WriteRequest request, CancellationToken ct)
    {
        var result = await AttemptAsync(request, reload: false, ct).ConfigureAwait(false)
            ?? await AttemptAsync(request, reload: true, ct).ConfigureAwait(false);
        return result ?? BksResult<BksReply>.Failure(
            BksError.Engine(BksErrorCodes.CatalogChanged, "O catálogo mudou durante a chamada. Tente de novo."));
    }

    /// <summary>Nulo quando vale reler o catálogo: a versão em memória pode não ser mais a corrente. Nada foi gravado.</summary>
    private async Task<BksResult<BksReply>?> AttemptAsync(WriteRequest request, bool reload, CancellationToken ct)
    {
        var kind = request switch
        {
            { ReversesAuthorizationCode: not null } => CallKind.Reverse,
            { Flow: var flow } when flow == TransactionFlow.Prepare => CallKind.Prepare,
            _ => CallKind.Execute,
        };
        var found = await lookup.FindAsync(request.Database, request.Code, kind, request.Steps, reload, ct).ConfigureAwait(false);
        if (!found.IsSuccess)
        {
            return reload ? BksResult<BksReply>.Failure(found.Errors) : null;
        }

        var ready = found.Value!;
        var transaction = request.Caller.Context(
            ready.Entry.Code, ready.Entry.Tag, ready.Entry.Version, request.Flow.Phase, request.IdempotencyKey, reversesAuthorizationCode: request.ReversesAuthorizationCode);
        var input = await InputSteps.RunAsync(ready.Entry, transaction, request.Steps, request.Payload, ct).ConfigureAwait(false);
        if (input.Errors.Count > 0)
        {
            return input.LayoutRefused && !reload ? null : BksResult<BksReply>.Failure(input.Errors);
        }

        if (ready.Entry.Input.HasSensitive && request.SensitiveKey is null)
        {
            return Refuse(BksErrorCodes.SensitiveKeyMissing, "A transação tem campo sensível, e o tenant não tem chave de HMAC.");
        }

        return await RunAsync(request, ready, input.Context, ct).ConfigureAwait(false);
    }

    /// <summary>Nulo quando o catálogo mudou: a procedure não gravou nada e o motor relê a linha.</summary>
    private static async Task<BksResult<BksReply>?> RunAsync(WriteRequest request, ReadyEntry ready, BksStepContext context, CancellationToken ct)
    {
        var layout = ready.Entry.Input;
        var completed = request.Steps.PreProcessing is null ? null : layout.WithoutSensitive(context.Payload.Json);
        var digest = request.SensitiveKey is null ? null : SensitiveDigest.Compute(layout, request.Payload.Json, request.SensitiveKey, context.Transaction);
        var (reply, state) = await TemplateCall.RunAsync(
            request.Database, ready, context, request.Flow, layout.WithoutSensitive(request.Payload.Json), completed, digest, ct).ConfigureAwait(false);
        return state.Outcome switch
        {
            "Stale" => null,
            "Conflict" => Refuse(BksErrorCodes.KeyConflict, "A chave de idempotência já foi usada em outro pedido."),
            "OriginalNotFound" => Refuse(BksErrorCodes.ReversalOriginalNotFound, "A transação a estornar não existe neste tenant para este código."),
            "OriginalNotConfirmed" => Refuse(BksErrorCodes.ReversalOriginalNotConfirmed, "A transação a estornar não está confirmada."),
            "AlreadyReversed" => Refuse(BksErrorCodes.ReversalAlreadyReversed, "A transação já tem estorno."),
            "Replay" when state.Status is { } status && status != "Running" => TemplateCall.Answer(reply, state, isReplay: true),
            "Done" when state.Status is not null => await DoneAsync(request, context, reply, state, ct).ConfigureAwait(false),
            _ => TemplateCall.StateMissing(ready),
        };
    }

    private static async Task<BksResult<BksReply>> DoneAsync(WriteRequest request, BksStepContext context, RunReply reply, RunState state, CancellationToken ct)
    {
        var answer = TemplateCall.Answer(reply, state, isReplay: false);
        if (!answer.IsSuccess || request.Flow == TransactionFlow.Validate)
        {
            return answer;
        }

        var done = context with { Transaction = context.Transaction with { AuthorizationCode = state.AuthorizationCode } };
        return BksResult<BksReply>.Success(await PostProcessing.RunAsync(request.Steps, done, answer.Value!, ct).ConfigureAwait(false));
    }

    private static BksResult<BksReply> Refuse(int code, string message) =>
        BksResult<BksReply>.Failure(BksError.Engine(code, message));

    private sealed record WriteRequest(
        IEngineDatabase Database, BksSecret? SensitiveKey, Caller Caller, StepSet Steps, int Code, BksPayload Payload, string? IdempotencyKey,
        long? ReversesAuthorizationCode, TransactionFlow Flow);
}
