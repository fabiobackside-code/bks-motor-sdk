using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>A leitura do log com o span <c>bks.transaction.read</c> em volta de cada chamada à porta.</summary>
internal sealed class TracedLogReader(ITransactionLogReader inner) : ITransactionLogReader
{
    public async Task<BksResult<RecordedTransaction?>> ReadAsync(string tenantId, long transactionSeqLogId, CancellationToken ct)
    {
        using var step = PipelineStep.OpenRead();
        return step.Close(await inner.ReadAsync(tenantId, transactionSeqLogId, ct).ConfigureAwait(false));
    }

    public async Task<BksResult<KeyedRead>> ReadByKeyAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct)
    {
        using var step = PipelineStep.OpenRead();
        return step.Close(await inner.ReadByKeyAsync(tenantId, channel, idempotencyKey, ct).ConfigureAwait(false));
    }

    public async Task<BksResult<IReadOnlyList<KeyStep>>> ReadTrailAsync(string tenantId, string? channel, string idempotencyKey, CancellationToken ct)
    {
        using var step = PipelineStep.OpenRead();
        return step.Close(await inner.ReadTrailAsync(tenantId, channel, idempotencyKey, ct).ConfigureAwait(false));
    }
}
