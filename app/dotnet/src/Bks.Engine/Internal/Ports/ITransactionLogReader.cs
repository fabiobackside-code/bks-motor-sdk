using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Ports;

/// <summary>A leitura de uma transação no log de negócio, da chave e da trilha dela, sem gravar nada.</summary>
internal interface ITransactionLogReader
{
    /// <summary>A transação do NSU no tenant; nula quando ela não existe.</summary>
    Task<BksResult<RecordedTransaction?>> ReadAsync(string tenantId, long transactionSeqLogId, CancellationToken ct);

    /// <summary>A transação e a chave pela chave e pelo canal no tenant; cada parte é nula quando não existe.</summary>
    Task<BksResult<KeyedRead>> ReadByKeyAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct);

    /// <summary>Os passos da trilha da chave, em ordem; vazia quando a chave não tem trilha.</summary>
    Task<BksResult<IReadOnlyList<KeyStep>>> ReadTrailAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct);
}

/// <summary>O que a leitura pela chave achou: a linha do log e o estado da chave, cada um nulo quando não existe.</summary>
internal sealed record KeyedRead(RecordedTransaction? Log, KeyState? Key);

/// <summary>A chave como a leitura a viu: o estado, quem a abriu, o código e a idade pelo relógio do banco.</summary>
internal sealed record KeyState(int Status, string? TransactionCode, string? UserId, string? DeviceId, long AgeSeconds);

/// <summary>Um passo da trilha da chave: a action, o estado depois dela, o erro e quando.</summary>
internal sealed record KeyStep(BksAction Action, int Status, int? Code, string? Message, DateTimeOffset At);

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
    string? InfoCancel,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CompletedAt,
    DateOnly? ReferenceDate,
    long? ReversalOf);
