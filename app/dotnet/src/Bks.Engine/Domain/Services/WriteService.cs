using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Contracts;
using Bks.Engine.Domain.Core.Pipeline;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;

namespace Bks.Engine.Domain.Services;

/// <summary>A gravação: fase única, preparação de duas fases ou estorno. Um commit só, entre a [40] e a [50].</summary>
internal sealed class WriteService(EntryLookupService lookup)
{
    public async Task<BksResult<BksReply>> ExecuteAsync(
        IEngineDatabase database, BksSecret? sensitiveKey, Caller caller, StepSet steps, int code, BksPayload payload, string idempotencyKey,
        long? reversesAuthorizationCode, CancellationToken ct)
    {
        var request = new WriteRequest(database, sensitiveKey, caller, steps, code, payload, idempotencyKey, reversesAuthorizationCode);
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
        var transaction = request.Caller.Context(
            ready.Entry.Code, ready.Entry.Tag, ready.Entry.Version, ready.Phase, request.IdempotencyKey, reversesAuthorizationCode: request.ReversesAuthorizationCode);
        var input = await InputSteps.RunAsync(ready.Entry, transaction, request.Steps, request.Payload, ct).ConfigureAwait(false);
        if (input.Errors.Count > 0)
        {
            return input.LayoutRefused && !reload ? null : BksResult<BksReply>.Failure(input.Errors);
        }

        if (ready.Entry.Input.HasSensitive && request.SensitiveKey is null)
        {
            return Refuse(BksErrorCodes.SensitiveKeyMissing, "A transação tem campo sensível, e o tenant não tem chave de HMAC.");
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
            ? BksResult<BksReply>.Success(new(output.Value!, authorizationCode, IsReplay: false,
                Status: prepare ? BksTransactionStatus.Prepared : BksTransactionStatus.Succeeded))
            : BksResult<BksReply>.Failure(output.Errors);
    }

    private static BksReply Replay(Registration registration, BksTransactionStatus status) =>
        new(BksPayload.Parse(registration.Output ?? "{}"), registration.AuthorizationCode, IsReplay: true, Status: status);

    private static BksResult<BksReply> Refuse(int code, string message) =>
        BksResult<BksReply>.Failure(BksError.Engine(code, message));

    private sealed record WriteRequest(
        IEngineDatabase Database, BksSecret? SensitiveKey, Caller Caller, StepSet Steps, int Code, BksPayload Payload, string IdempotencyKey, long? ReversesAuthorizationCode);
}
