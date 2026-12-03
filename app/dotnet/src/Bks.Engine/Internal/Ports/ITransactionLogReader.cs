using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Internal.Ports;

/// <summary>A leitura de uma transação no log de negócio, sem gravar nada.</summary>
internal interface ITransactionLogReader
{
    /// <summary>A transação do NSU no tenant; nula quando ela não existe.</summary>
    Task<BksResult<RecordedTransaction?>> ReadAsync(string tenantId, long transactionSeqLogId, CancellationToken ct);
}

/// <summary>O que o log gravou de uma transação: o cabeçalho, o estado e o que cada action guardou.</summary>
internal sealed record RecordedTransaction(
    long TransactionSeqLogId,
    string TransactionCode,
    string UserId,
    string DeviceId,
    string Channel,
    string? ApproverId,
    string? IdempotencyKey,
    bool Confirmed,
    bool Reversed,
    long? ReversalTransactionId,
    string? InfoExecute,
    string? InfoConfirm,
    string? InfoCancel);
