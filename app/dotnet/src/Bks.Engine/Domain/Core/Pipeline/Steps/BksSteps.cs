using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace Bks.Engine;

/// <summary>Uma etapa em código. A ordem é do motor: [10] pré, [20] validação, [30] registro, [40] processamento, [50] pós. Toda etapa roda em toda fase.</summary>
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

/// <summary>[20] Regra que só olha a entrada. Roda também no reenvio; regra de saldo ou de hora fica no processamento.</summary>
public abstract class BksValidationStep : BksStep
{
    /// <summary>Os erros; vazia libera.</summary>
    public abstract Task<IReadOnlyList<BksError>> RunAsync(BksStepContext context, CancellationToken ct);
}

/// <summary>[40] O efeito de negócio em código, na mesma transação de banco do log. No desfazimento, desfaz o que a preparação fez.</summary>
public abstract class BksProcessingStep : BksStep
{
    /// <summary>
    /// A saída, ou a falha. Erro <see cref="BksErrorKind.Business"/> desfaz o efeito e fica no log;
    /// qualquer outro desfaz tudo e libera a chave.
    /// </summary>
    public abstract Task<BksResult<BksPayload>> RunAsync(BksProcessingContext context, CancellationToken ct);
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
    public string TransactionCode => Transaction.TransactionCode;

    /// <summary>O tenant da sessão.</summary>
    public string TenantId => Transaction.TenantId;

    /// <summary>A fase desta chamada.</summary>
    public BksPhase Phase => Transaction.Phase;
}

/// <summary>O contexto do pós-processamento.</summary>
public sealed record BksPostProcessingContext(BksStepContext Call, BksReply Reply);

/// <summary>O contexto do processamento, com a conexão já dentro da transação.</summary>
public sealed class BksProcessingContext
{
    private readonly Func<CancellationToken, Task<BksResult<BksPayload>>>? callProcedure;

    internal BksProcessingContext(
        BksStepContext call, DbConnection connection, Func<CancellationToken, Task<BksResult<BksPayload>>>? callProcedure)
    {
        (Call, Connection) = (call, connection);
        this.callProcedure = callProcedure;
    }

    /// <summary>A chamada e a entrada completa.</summary>
    public BksStepContext Call { get; }

    /// <summary>O número de autorização da transação.</summary>
    public long AuthorizationCode => Call.Transaction.AuthorizationCode!.Value;

    /// <summary>A conexão da transação. O commit é do motor: um commit feito aqui é recusado pelo banco.</summary>
    public DbConnection Connection { get; }

    /// <summary>Chama a procedure do catálogo dentro da mesma transação.</summary>
    public Task<BksResult<BksPayload>> CallProcedureAsync(CancellationToken ct) => callProcedure is null
        ? throw new InvalidOperationException($"A transação {Call.TransactionCode} não tem procedure no catálogo.")
        : callProcedure(ct);
}
