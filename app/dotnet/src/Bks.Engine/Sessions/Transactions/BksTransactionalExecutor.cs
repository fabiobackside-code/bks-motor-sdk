using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Pipeline;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Sessions.Transactions;

/// <summary>A base de toda transação, de gravação ou de consulta; cada action chama, por padrão, a <c>spt</c> que recebe.</summary>
/// <typeparam name="TEnvelope">O envelope da transação.</typeparam>
/// <typeparam name="TValidation">O que o <c>Validate</c> traz para a regra.</typeparam>
/// <typeparam name="TOut">A saída da transação.</typeparam>
public abstract class BksTransactionalExecutor<TEnvelope, TValidation, TOut> : BksExecutor<TEnvelope, TOut>
    where TEnvelope : BksTransactionEnvelope<TOut>
{
    /// <summary>Cria o executor; as portas da aplicação entram pelo construtor de quem deriva.</summary>
    protected BksTransactionalExecutor()
    {
    }

    /// <summary>Valida chamando a <c>spt</c> com <c>Validate</c>; devolve o que ela trouxe.</summary>
    protected virtual Task<BksResult<TValidation>> ValidateAsync(TEnvelope envelope, BksSptCall<TValidation> query, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(query);
        return query(ct);
    }

    /// <summary>Decide sobre o que o <c>Validate</c> trouxe; a falha encerra a transação antes do <c>Execute</c>.</summary>
    protected abstract Task<BksResult<TValidation>> ApplyRuleAsync(TEnvelope envelope, TValidation validation, CancellationToken ct);

    /// <summary>Executa chamando a <c>spt</c> com <c>Execute</c>.</summary>
    protected virtual Task<BksResult<TOut>> ExecuteAsync(TEnvelope envelope, BksSptCall<TOut> persist, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(persist);
        return persist(ct);
    }

    /// <summary>Confirma chamando a <c>spt</c> com <c>Confirm</c>; recebe a saída do <c>Execute</c>.</summary>
    protected virtual Task<BksResult<TOut>> ConfirmAsync(TEnvelope envelope, TOut output, BksSptCall<TOut> persist, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(persist);
        return persist(ct);
    }

    /// <summary>Conduz validar, regra, executar e confirmar; para na regra na avaliação e no <c>Execute</c> no modo pendente; a saída é a do <c>Confirm</c> e, vazia, a do <c>Execute</c>.</summary>
    internal sealed override async Task<BksResult<TOut>> RunAsync(
        TEnvelope envelope, BksActionMessage input, ActionGateway gateway, CancellationToken ct)
    {
        try
        {
            var validate = gateway.Bind<TValidation>(BksAction.Validate, input);
            var ruled = await RuleAsync(envelope, validate.Checked(await ValidateAsync(envelope, validate.Call, ct).ConfigureAwait(false)), gateway, ct).ConfigureAwait(false);
            if (!ruled.IsSuccess || gateway.StopsAfterRule)
            {
                return ruled.IsSuccess ? BksResult<TOut>.Success(default!) : BksResult<TOut>.Failure(ruled.Errors);
            }

            var execute = gateway.Bind<TOut>(BksAction.Execute, input);
            var executed = execute.Checked(await ExecuteAsync(envelope, execute.Call, ct).ConfigureAwait(false));
            var result = executed.IsSuccess && !gateway.StopsAfterExecute
                ? await ConfirmOrKeepAsync(envelope, executed, gateway, ct).ConfigureAwait(false)
                : executed;
            return result.IsSuccess ? result : await CompensateAsync(envelope, gateway, result, ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested && gateway.ShouldCompensate(null))
        {
            await CompensateAsync(envelope, gateway, BksResult<TOut>.Failure(gateway.CancellationCause), ct).ConfigureAwait(false);
            throw;
        }
        catch (Exception exception) when (CallCancellation.IsFailure(exception, ct) && gateway.ShouldCompensate(null))
        {
            TransactionTelemetry.TagException(exception);
            return await CompensateAsync(envelope, gateway, BksResult<TOut>.Failure(TransactionErrors.Unexpected()), ct).ConfigureAwait(false);
        }
    }

    /// <summary>Confirma ou cancela a pendente pela causa, sem compensar; a saída é a da action e, vazia, a do <c>Execute</c>.</summary>
    internal sealed override async Task<BksResult<TOut>> DecideAsync(
        TEnvelope envelope, TOut executed, BksAction decision, BksError cause, ActionGateway gateway, CancellationToken ct)
    {
        var confirms = decision == BksAction.Confirm;
        var call = gateway.Bind<TOut>(decision, confirms ? envelope.ToConfirmMessage(executed) : envelope.ToCancelMessage(cause));
        var decided = await call.SettleAsync(confirms
            ? ConfirmAsync(envelope, executed, call.Call, ct)
            : CancelAsync(envelope, cause, call.Call, ct)).ConfigureAwait(false);
        return call.CameEmpty(decided) ? BksResult<TOut>.Success(executed) : decided;
    }

    private async Task<BksResult<TValidation>> RuleAsync(
        TEnvelope envelope, BksResult<TValidation> validated, ActionGateway gateway, CancellationToken ct) =>
        !validated.IsSuccess || gateway.RuleInSpt ? validated : await ApplyRuleAsync(envelope, validated.Value!, ct).ConfigureAwait(false);

    private async Task<BksResult<TOut>> ConfirmOrKeepAsync(
        TEnvelope envelope, BksResult<TOut> executed, ActionGateway gateway, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var output = executed.Value!;
        var confirm = gateway.Bind<TOut>(BksAction.Confirm, envelope.ToConfirmMessage(output));
        var confirmed = await confirm.SettleAsync(ConfirmAsync(envelope, output, confirm.Call, ct)).ConfigureAwait(false);
        return confirm.CameEmpty(confirmed) ? executed : confirmed;
    }

    /// <summary>Desfaz a transação pelo <c>Cancel</c>, com a causa no fim da coleção; o gateway escolhe o estado esperado.</summary>
    internal sealed override Task<BksResult<TOut>> UndoAsync(TEnvelope envelope, IReadOnlyList<BksError> errors, ActionGateway gateway, CancellationToken ct) =>
        gateway.UndoAsync(this, envelope, errors, ct);

    private Task<BksResult<TOut>> CompensateAsync(TEnvelope envelope, ActionGateway gateway, BksResult<TOut> failure, CancellationToken ct) =>
        gateway.CompensateAsync(this, envelope, failure, ct);

    /// <summary>A entrada do gateway no <c>CancelAsync</c>, que é protegido.</summary>
    internal Task<BksResult<TOut>> CancelThroughAsync(TEnvelope envelope, BksError cause, BksSptCall<TOut> persist, CancellationToken ct) =>
        CancelAsync(envelope, cause, persist, ct);

    /// <summary>Compensa chamando a <c>spt</c> com <c>Cancel</c>; recebe o primeiro erro da falha.</summary>
    protected virtual Task<BksResult<TOut>> CancelAsync(TEnvelope envelope, BksError cause, BksSptCall<TOut> persist, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(persist);
        return persist(ct);
    }
}
