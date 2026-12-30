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

/// <summary>
/// A gravação: fase única, preparação de duas fases, estorno ou só a validação. A procedure no template recebe uma CALL só,
/// que grava o estado e comita; a transação com etapa em código ou de outro contrato segue com o motor abrindo e comitando.
/// </summary>
internal sealed class WriteService(EntryLookupService lookup)
{
    public Task<BksResult<BksReply>> ExecuteAsync(
        IEngineDatabase database, BksSecret? sensitiveKey, Caller caller, StepSet steps, int code, BksPayload payload, string idempotencyKey,
        long? reversesAuthorizationCode, CancellationToken ct) =>
        WriteAsync(new(database, sensitiveKey, caller, steps, code, payload, idempotencyKey, reversesAuthorizationCode, ValidateOnly: false), ct);

    /// <summary>Roda só a ação Validate da procedure, em somente leitura: sem chave, sem log e sem a [50].</summary>
    public Task<BksResult<BksReply>> ValidateAsync(
        IEngineDatabase database, BksSecret? sensitiveKey, Caller caller, StepSet steps, int code, BksPayload payload, CancellationToken ct) =>
        WriteAsync(new(database, sensitiveKey, caller, steps, code, payload, IdempotencyKey: null, ReversesAuthorizationCode: null, ValidateOnly: true), ct);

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
        var kind = request.ReversesAuthorizationCode is null ? CallKind.Execute : CallKind.Reverse;
        var found = await lookup.FindAsync(request.Database, request.Code, kind, request.Steps, reload, ct).ConfigureAwait(false);
        if (!found.IsSuccess)
        {
            return reload ? BksResult<BksReply>.Failure(found.Errors) : null;
        }

        var ready = found.Value!;
        var inDatabase = RunsInDatabase(ready, request);
        if (request.ValidateOnly && !inDatabase)
        {
            return Refuse(BksErrorCodes.NotSupported, "A validação em separado pede a procedure no template, sem etapa de processamento em código.");
        }

        var phase = request.ValidateOnly ? BksPhase.Validate : ready.Phase;
        var transaction = request.Caller.Context(
            ready.Entry.Code, ready.Entry.Tag, ready.Entry.Version, phase, request.IdempotencyKey, reversesAuthorizationCode: request.ReversesAuthorizationCode);
        var input = await InputSteps.RunAsync(ready.Entry, transaction, request.Steps, request.Payload, ct).ConfigureAwait(false);
        if (input.Errors.Count > 0)
        {
            return input.LayoutRefused && !reload ? null : BksResult<BksReply>.Failure(input.Errors);
        }

        if (ready.Entry.Input.HasSensitive && request.SensitiveKey is null)
        {
            return Refuse(BksErrorCodes.SensitiveKeyMissing, "A transação tem campo sensível, e o tenant não tem chave de HMAC.");
        }

        if (inDatabase)
        {
            var flow = request.ValidateOnly ? TransactionFlow.Validate : TransactionFlow.Single;
            return await RunAsync(request, ready, input.Context, flow, ct).ConfigureAwait(false);
        }

        var (registration, reply) = await WriteAsync(request, ready, input.Context, ct).ConfigureAwait(false);
        if (registration.Outcome == RegistrationOutcome.Stale)
        {
            return null;
        }

        if (registration.Outcome != RegistrationOutcome.Registered || !reply!.IsSuccess)
        {
            return reply;
        }

        var done = input.Context with { Transaction = input.Context.Transaction with { AuthorizationCode = registration.AuthorizationCode } };
        return BksResult<BksReply>.Success(await PostProcessing.RunAsync(request.Steps, done, reply.Value!, ct).ConfigureAwait(false));
    }

    private static async Task<(Registration Registration, BksResult<BksReply>? Reply)> WriteAsync(
        WriteRequest request, ReadyEntry ready, BksStepContext context, CancellationToken ct)
    {
        var layout = ready.Entry.Input;
        var completed = request.Steps.PreProcessing is null ? null : layout.WithoutSensitive(context.Payload.Json);
        var digest = request.SensitiveKey is null ? null : SensitiveDigest.Compute(layout, request.Payload.Json, request.SensitiveKey, context.Transaction);
        var transaction = await request.Database.BeginAsync(ct).ConfigureAwait(false);
        await using (transaction.ConfigureAwait(false))
        {
            var registration = await transaction.RegisterAsync(
                ready.Entry, context.Transaction, layout.WithoutSensitive(request.Payload.Json), completed, digest, ct).ConfigureAwait(false);
            return (registration, registration.Outcome switch
            {
                RegistrationOutcome.Stale => null,
                RegistrationOutcome.Conflict => Refuse(BksErrorCodes.KeyConflict, "A chave de idempotência já foi usada em outro pedido."),
                RegistrationOutcome.OriginalNotFound => Refuse(BksErrorCodes.ReversalOriginalNotFound, "A transação a estornar não existe neste tenant para este código."),
                RegistrationOutcome.OriginalNotConfirmed => Refuse(BksErrorCodes.ReversalOriginalNotConfirmed, "A transação a estornar não está confirmada."),
                RegistrationOutcome.AlreadyReversed => Refuse(BksErrorCodes.ReversalAlreadyReversed, "A transação já tem estorno."),
                RegistrationOutcome.Refused => BksResult<BksReply>.Failure(RefusalJson.Read(registration.Refusal!)),
                RegistrationOutcome.Succeeded => BksResult<BksReply>.Success(Replay(registration, BksTransactionStatus.Succeeded)),
                RegistrationOutcome.Prepared => BksResult<BksReply>.Success(Replay(registration, BksTransactionStatus.Prepared)),
                RegistrationOutcome.Undone => BksResult<BksReply>.Success(Replay(registration, BksTransactionStatus.Undone)),
                _ => await ProcessAsync(transaction, request, ready, context, registration.AuthorizationCode, ct).ConfigureAwait(false),
            });
        }
    }

    private static async Task<BksResult<BksReply>> ProcessAsync(
        IEngineTransaction transaction, WriteRequest request, ReadyEntry ready, BksStepContext context, long authorizationCode, CancellationToken ct)
    {
        var registered = context with { Transaction = context.Transaction with { AuthorizationCode = authorizationCode } };
        var output = await ProcessingService.RunAsync(transaction, ready, request.Steps, registered, ct).ConfigureAwait(false);
        if (output.Errors.Any(static error => error.Kind != BksErrorKind.Business))
        {
            return BksResult<BksReply>.Failure(output.Errors);
        }

        var prepare = ready.Entry.Mode == TransactionMode.TwoPhase;
        var safeOutput = output.IsSuccess ? ready.Entry.Output.WithoutSensitive(output.Value!.Json) : null;
        var refusal = output.IsSuccess ? null : RefusalJson.Write(output.Errors);
        await transaction.FinishAsync(context.TenantId, authorizationCode, safeOutput, refusal, prepare, ct).ConfigureAwait(false);
        await transaction.CommitAsync().ConfigureAwait(false);
        return output.IsSuccess
            ? BksResult<BksReply>.Success(new(output.Value!, authorizationCode, isReplay: false,
                prepare ? BksTransactionStatus.Prepared : BksTransactionStatus.Succeeded))
            : BksResult<BksReply>.Failure(output.Errors);
    }

    /// <summary>A procedure no template, sem etapa em código. A de duas fases ainda prepara pelo motor, salvo na validação.</summary>
    private static bool RunsInDatabase(ReadyEntry ready, WriteRequest request) =>
        ready.Entry.Contract == BksContract.ContractName
        && ready.Entry.ProcedureName is not null
        && request.Steps.Processing is null
        && (request.ValidateOnly || ready.Entry.Mode == TransactionMode.SinglePhase);

    /// <summary>Nulo quando o catálogo mudou: a procedure não gravou nada e o motor relê a linha.</summary>
    private static async Task<BksResult<BksReply>?> RunAsync(
        WriteRequest request, ReadyEntry ready, BksStepContext context, TransactionFlow flow, CancellationToken ct)
    {
        var layout = ready.Entry.Input;
        var completed = request.Steps.PreProcessing is null ? null : layout.WithoutSensitive(context.Payload.Json);
        var digest = request.SensitiveKey is null ? null : SensitiveDigest.Compute(layout, request.Payload.Json, request.SensitiveKey, context.Transaction);
        var received = new JsonObject
        {
            ["input"] = JsonNode.Parse(layout.WithoutSensitive(request.Payload.Json)),
            ["completedInput"] = completed is null ? null : JsonNode.Parse(completed),
            ["sensitiveDigest"] = digest,
        };
        var call = new RunCall(
            ready.Entry.ProcedureName!, ready.Entry.TimeoutSeconds, ContextJson.Header(context.Transaction, flow), context.Payload.Json, received.ToJsonString());
        var reply = await request.Database.RunAsync(call, ct).ConfigureAwait(false);
        var state = RunState.Read(reply.State);
        return state.Outcome switch
        {
            "Stale" => null,
            "Conflict" => Refuse(BksErrorCodes.KeyConflict, "A chave de idempotência já foi usada em outro pedido."),
            "OriginalNotFound" => Refuse(BksErrorCodes.ReversalOriginalNotFound, "A transação a estornar não existe neste tenant para este código."),
            "OriginalNotConfirmed" => Refuse(BksErrorCodes.ReversalOriginalNotConfirmed, "A transação a estornar não está confirmada."),
            "AlreadyReversed" => Refuse(BksErrorCodes.ReversalAlreadyReversed, "A transação já tem estorno."),
            "Replay" when state.Status is { } status && status != "Running" => Answer(reply, state, isReplay: true),
            "Done" when state.Status is not null => await DoneAsync(request, context, flow, reply, state, ct).ConfigureAwait(false),
            _ => Refuse(BksErrorCodes.StateMissing, "A procedure voltou sem o estado do template em pState.", ready.Entry.ProcedureName!),
        };
    }

    private static async Task<BksResult<BksReply>> DoneAsync(
        WriteRequest request, BksStepContext context, TransactionFlow flow, RunReply reply, RunState state, CancellationToken ct)
    {
        var answer = Answer(reply, state, isReplay: false);
        if (!answer.IsSuccess || flow == TransactionFlow.Validate)
        {
            return answer;
        }

        var done = context with { Transaction = context.Transaction with { AuthorizationCode = state.AuthorizationCode } };
        return BksResult<BksReply>.Success(await PostProcessing.RunAsync(request.Steps, done, answer.Value!, ct).ConfigureAwait(false));
    }

    /// <summary>A recusa de negócio vem gravada no formato do log, na primeira resposta e no reenvio.</summary>
    private static BksResult<BksReply> Answer(RunReply reply, RunState state, bool isReplay) => state.Status == "Refused"
        ? BksResult<BksReply>.Failure(RefusalJson.Read(reply.Error ?? "{}"))
        : BksResult<BksReply>.Success(new(BksPayload.Parse(reply.Output ?? "{}"), state.AuthorizationCode, isReplay, state.Status switch
        {
            "Prepared" => BksTransactionStatus.Prepared,
            "Undone" => BksTransactionStatus.Undone,
            _ => BksTransactionStatus.Succeeded,
        }));

    private static BksReply Replay(Registration registration, BksTransactionStatus status) =>
        new(BksPayload.Parse(registration.Output ?? "{}"), registration.AuthorizationCode, isReplay: true, status);

    private static BksResult<BksReply> Refuse(int code, string message, string source = BksError.EngineSource) =>
        BksResult<BksReply>.Failure(BksError.Engine(code, message, source: source));

    private sealed record WriteRequest(
        IEngineDatabase Database, BksSecret? SensitiveKey, Caller Caller, StepSet Steps, int Code, BksPayload Payload, string? IdempotencyKey,
        long? ReversesAuthorizationCode, bool ValidateOnly);

    /// <summary>O pState do template: outcome, status e o número de autorização.</summary>
    private sealed record RunState(string? Outcome, string? Status, long? AuthorizationCode)
    {
        public static RunState Read(string? json)
        {
            var fields = json is null ? null : JsonNode.Parse(json) as JsonObject;
            return new(Text(fields, "outcome"), Text(fields, "status"), fields?["authorizationCode"] is JsonValue code && code.TryGetValue(out long number) ? number : null);
        }

        private static string? Text(JsonObject? fields, string name) =>
            fields?[name] is JsonValue value && value.TryGetValue(out string? text) ? text : null;
    }
}
