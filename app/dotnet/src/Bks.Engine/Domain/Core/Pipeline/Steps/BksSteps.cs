using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Bks.Engine;

/// <summary>Uma etapa em código. A ordem é do motor: [10] pré, [20] validação, a CALL da procedure e [50] pós. Toda etapa roda em toda fase.</summary>
public abstract class BksStep
{
    private protected BksStep()
    {
    }
}

/// <summary>[10] Completa a entrada antes da conferência. Roda também no reenvio, então não deve ter efeito fora dela.</summary>
public abstract class BksPreProcessingStep : BksStep
{
    /// <summary>A entrada completa, ou a recusa. Só pode acrescentar campos que o layout tem.</summary>
    public abstract Task<BksResult<BksPayload>> RunAsync(BksStepContext context, CancellationToken ct);
}

/// <summary>[20] Regra que só olha a entrada. Roda também no reenvio; regra de saldo ou de hora fica na procedure.</summary>
public abstract class BksValidationStep : BksStep
{
    /// <summary>Os erros; vazia libera.</summary>
    public abstract Task<IReadOnlyList<BksError>> RunAsync(BksStepContext context, CancellationToken ct);
}

/// <summary>[50] Roda uma vez por fase, depois do commit e só no sucesso. A falha não desfaz nada nem se repete no reenvio.</summary>
public abstract class BksPostProcessingStep : BksStep
{
    /// <summary>Reage à transação concluída.</summary>
    public abstract Task RunAsync(BksPostProcessingContext context, CancellationToken ct);
}

/// <summary>O que toda etapa recebe: o contexto da transação e a entrada.</summary>
public sealed record BksStepContext(BksTransactionContext Transaction, BksPayload Payload)
{
    /// <summary>O código da transação.</summary>
    public int TransactionCode => Transaction.TransactionCode;

    /// <summary>O tenant da sessão.</summary>
    public string TenantId => Transaction.TenantId;

    /// <summary>A fase desta chamada.</summary>
    public BksPhase Phase => Transaction.Phase;
}

/// <summary>O contexto do pós-processamento.</summary>
public sealed record BksPostProcessingContext(BksStepContext Call, BksReply Reply);
