using System;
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

    /// <summary>Conduz validar, regra, executar e confirmar; a saída é a do <c>Confirm</c> e, vazia, a do <c>Execute</c>.</summary>
    internal sealed override async Task<BksResult<TOut>> RunAsync(
        TEnvelope envelope, BksActionMessage input, ActionGateway gateway, CancellationToken ct)
    {
        var validated = await gateway.RunAsync<TValidation>(BksAction.Validate, input, query => ValidateAsync(envelope, query, ct));
        if (!validated.IsSuccess)
        {
            return BksResult<TOut>.Failure(validated.Errors);
        }

        if (!gateway.RuleInSpt)
        {
            var ruled = await ApplyRuleAsync(envelope, validated.Value!, ct);
            if (!ruled.IsSuccess)
            {
                return BksResult<TOut>.Failure(ruled.Errors);
            }
        }

        var executed = await gateway.RunAsync<TOut>(BksAction.Execute, input, persist => ExecuteAsync(envelope, persist, ct));
        if (!executed.IsSuccess)
        {
            return executed;
        }

        var output = executed.Value!;
        var confirmed = await gateway.RunAsync<TOut>(
            BksAction.Confirm, envelope.ToConfirmMessage(output), persist => ConfirmAsync(envelope, output, persist, ct));
        return !confirmed.IsSuccess || confirmed.Value is not null ? confirmed : executed;
    }

    /// <summary>Compensa chamando a <c>spt</c> com <c>Cancel</c>; recebe o primeiro erro da falha.</summary>
    protected virtual Task<BksResult<TOut>> CancelAsync(TEnvelope envelope, BksError cause, BksSptCall<TOut> persist, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(persist);
        return persist(ct);
    }
}
