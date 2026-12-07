using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Ports;

/// <summary>A chave de idempotência no banco: a consulta do desfecho e o pedido do estado 1.</summary>
internal interface IIdempotencyStore
{
    /// <summary>O desfecho da chave do contexto; <see cref="KeyOutcome.Absent"/> quando ela não existe.</summary>
    Task<BksResult<KeyOutcome>> ReadAsync(BksTransactionContext context, CancellationToken ct);

    /// <summary>Pede o estado 1 para a chave do contexto; devolve 0 quando outra execução chegou antes.</summary>
    Task<BksResult<int>> RequestAsync(BksTransactionContext context, CancellationToken ct);

    /// <summary>Grava a chave do contexto em 4, aguardando decisão, com o número da transação e a saída do <c>Execute</c>.</summary>
    Task<BksResult<int>> AwaitDecisionAsync(BksTransactionContext context, long transactionId, string? rawData, CancellationToken ct);

    /// <summary>Conclui a chave do contexto em 3, com o erro da falha antes do commit do <c>Execute</c>.</summary>
    Task<BksResult<int>> FailAsync(BksTransactionContext context, BksError error, CancellationToken ct);

    /// <summary>Conclui em 3 a chave do contexto só se ela está em 1 e sem linha no log, sob o lock da chave; devolve 0 quando recusa, sem mudar nada.</summary>
    Task<BksResult<int>> CloseUnloggedAsync(BksTransactionContext context, BksError error, CancellationToken ct);

    /// <summary>Acrescenta à trilha da chave do contexto o passo da action com o erro, sem mudar o estado da chave.</summary>
    Task<BksResult<int>> RecordAttemptAsync(BksTransactionContext context, BksAction action, BksError error, CancellationToken ct);
}
