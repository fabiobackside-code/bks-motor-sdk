using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Ports;

/// <summary>O runner que chama a <c>spt</c> por <c>CALL</c> e devolve o estado dela com o resultado.</summary>
internal interface ISptRunner
{
    Task<BksResult<SptOutcome>> RunAsync(SptCall call, CancellationToken ct);
}

/// <summary>Uma chamada à <c>spt</c>: o contexto da transação, a máscara e as mensagens já serializadas.</summary>
internal sealed record SptCall(
    BksTransactionContext Context,
    string SptName,
    int Action,
    long TransactionSeqLogId,
    string? ExpectedStatus,
    string? TargetStatus,
    string ContextJson,
    string PayloadJson,
    int TimeoutSeconds);

/// <summary>O que a <c>spt</c> devolveu: status, saída, erro e o id da transação.</summary>
internal sealed record SptOutcome(int Status, string? PayloadOut, string? Error, long TransactionSeqLogId);
