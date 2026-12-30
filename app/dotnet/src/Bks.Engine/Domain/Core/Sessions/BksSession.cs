using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Adapters.Outbound.Telemetry;
using Bks.Engine.Domain.Core.Pipeline;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Core.Transactions;
using Bks.Engine.Domain.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Domain.Core.Sessions;

internal sealed class BksSession(
    AsyncServiceScope scope, IEngineDatabase database, BksSecret? sensitiveKey, BksIdentity identity, Caller caller, StepPlans plans, WriteService write, DecisionService decide, QueryService query) : IBksSession
{
    private const int MaxKeyLength = 200;

    public Task<BksResult<BksReply>> ExecuteAsync(int transactionCode, BksPayload payload, string idempotencyKey, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return KeyRefusal(idempotencyKey) is { } refusal
            ? Task.FromResult(BksResult<BksReply>.Failure(refusal))
            : RunAsync("execute", transactionCode, steps => write.ExecuteAsync(database, sensitiveKey, caller, steps, transactionCode, payload, idempotencyKey, null, ct), ct);
    }

    public Task<BksResult<BksReply>> PrepareAsync(int transactionCode, BksPayload payload, string idempotencyKey, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return KeyRefusal(idempotencyKey) is { } refusal
            ? Task.FromResult(BksResult<BksReply>.Failure(refusal))
            : RunAsync("prepare", transactionCode, steps => write.PrepareAsync(database, sensitiveKey, caller, steps, transactionCode, payload, idempotencyKey, ct), ct);
    }

    public Task<BksResult<BksReply>> ValidateAsync(int transactionCode, BksPayload payload, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return RunAsync("validate", transactionCode, steps => write.ValidateAsync(database, sensitiveKey, caller, steps, transactionCode, payload, ct), ct);
    }

    public Task<BksResult<BksReply>> ReverseAsync(int reversalCode, long authorizationCode, BksPayload payload, string idempotencyKey, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return KeyRefusal(idempotencyKey) is { } refusal
            ? Task.FromResult(BksResult<BksReply>.Failure(refusal))
            : RunAsync("reverse", reversalCode, steps => write.ExecuteAsync(database, sensitiveKey, caller, steps, reversalCode, payload, idempotencyKey, authorizationCode, ct), ct);
    }

    public Task<BksResult<BksReply>> ConfirmAsync(BksTransactionLocator target, BksPayload payload, CancellationToken ct) =>
        DecideAsync("confirm", target, PreparedDecision.Confirm, payload, ct);

    public Task<BksResult<BksReply>> UndoAsync(BksTransactionLocator target, BksPayload payload, CancellationToken ct) =>
        DecideAsync("undo", target, PreparedDecision.Undo, payload, ct);

    public async Task<BksResult<IReadOnlyList<BksPreparedEntry>>> ListPreparedAsync(int limit, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        try
        {
            return BksResult<IReadOnlyList<BksPreparedEntry>>.Success(await database.ListPreparedAsync(caller.TenantId, limit, ct).ConfigureAwait(false));
        }
        catch (EngineDatabaseException failure)
        {
            return BksResult<IReadOnlyList<BksPreparedEntry>>.Failure(failure.Error);
        }
    }

    public async Task<BksResult<TResponse>> ExecuteAsync<TResponse>(BksTransaction<TResponse> transaction, string idempotencyKey, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        var code = transaction.GetType().GetCustomAttribute<BksCodeAttribute>()?.Code
            ?? throw new InvalidOperationException($"{transaction.GetType().Name} não tem o atributo BksCode.");
        var result = await ExecuteAsync(code, BksPayload.From<object>(transaction), idempotencyKey, ct).ConfigureAwait(false);
        return result.IsSuccess
            ? Typed<TResponse>(result.Value!)
            : BksResult<TResponse>.Failure(result.Errors);
    }

    private static BksResult<TResponse> Typed<TResponse>(BksReply reply)
    {
        try
        {
            return BksResult<TResponse>.Success(reply.Output.To<TResponse>()!);
        }
        catch (Exception exception)
        {
            var error = BksError.Engine(
                BksErrorCodes.ResponseUnreadable, "A transação foi gravada, mas a saída não converte para o tipo pedido.",
                source: typeof(TResponse).Name, exception: exception);
            return BksResult<TResponse>.Failure(error with { AuthorizationCode = reply.AuthorizationCode });
        }
    }

    private static BksError? KeyRefusal(string idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            return BksError.Engine(BksErrorCodes.KeyRequired, "A chave de idempotência é obrigatória.");
        }

        return idempotencyKey.Length > MaxKeyLength
            ? BksError.Engine(BksErrorCodes.KeyTooLong, $"A chave de idempotência passa de {MaxKeyLength} caracteres.")
            : null;
    }

    public Task<BksResult<BksReply>> QueryAsync(int transactionCode, BksPayload payload, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(payload);
        return RunAsync("query", transactionCode, steps => query.ExecuteAsync(database, caller, steps, transactionCode, payload, ct), ct);
    }

    public async Task<BksResult<BksLogEntry?>> FindTransactionAsync(BksTransactionLocator target, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(target);
        try
        {
            return BksResult<BksLogEntry?>.Success(await database.FindLogAsync(caller.TenantId, caller.Channel, target, ct).ConfigureAwait(false));
        }
        catch (EngineDatabaseException failure)
        {
            return BksResult<BksLogEntry?>.Failure(failure.Error);
        }
    }

    public ValueTask DisposeAsync() => scope.DisposeAsync();

    private async Task<BksResult<BksReply>> DecideAsync(
        string operation, BksTransactionLocator target, PreparedDecision decision, BksPayload payload, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(payload);
        using var measure = EngineTelemetry.Start(operation, null, caller.Channel);
        BksResult<BksReply> result;
        try
        {
            result = await decide.DecideAsync(
                database, sensitiveKey, caller, code => plans.Resolve(code, scope.ServiceProvider), target, decision, payload, RefusalAsync, ct).ConfigureAwait(false);
        }
        catch (EngineDatabaseException failure)
        {
            result = BksResult<BksReply>.Failure(failure.Error);
        }

        measure.Finish(result);
        return result;
    }

    private async Task<BksResult<BksReply>> RunAsync(string operation, int code, Func<StepSet, Task<BksResult<BksReply>>> run, CancellationToken ct)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(code);
        using var measure = EngineTelemetry.Start(operation, code, caller.Channel);
        BksResult<BksReply> result;
        try
        {
            var refusal = await RefusalAsync(code, ct).ConfigureAwait(false);
            result = refusal is null ? await run(plans.Resolve(code, scope.ServiceProvider)).ConfigureAwait(false) : BksResult<BksReply>.Failure(refusal);
        }
        catch (EngineDatabaseException failure)
        {
            result = BksResult<BksReply>.Failure(failure.Error);
        }

        measure.Finish(result);
        return result;
    }

    private async Task<IReadOnlyList<BksError>?> RefusalAsync(int code, CancellationToken ct)
    {
        var allowed = await scope.ServiceProvider.GetRequiredService<IBksAuthorizer>().AuthorizeAsync(identity, code, ct).ConfigureAwait(false);
        if (!allowed.IsSuccess)
        {
            return allowed.Errors;
        }

        return allowed.Value ? null : [BksError.Engine(BksErrorCodes.AccessDenied, "O usuário não pode chamar esta transação.")];
    }
}
