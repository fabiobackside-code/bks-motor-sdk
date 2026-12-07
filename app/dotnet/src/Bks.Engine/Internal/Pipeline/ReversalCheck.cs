using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Internal.Pipeline;

/// <summary>A ligação e a conferência da original do estorno, antes da chave e da <c>spt</c>.</summary>
internal sealed class ReversalCheck(ITransactionLogReader log)
{
    /// <summary>A rota de quem não é estorno: o código de estorno fora do <c>ReverseAsync</c> recusa com <c>40013</c>.</summary>
    public static BksError? RouteRefusal(string code, string? linked, BksExecutionMode mode) =>
        linked is not null && mode != BksExecutionMode.Reverse ? TransactionErrors.ReversalRouteMismatch(code) : null;

    /// <summary>A ligação, a original e a chave do estorno, nessa ordem; sucesso quando a <c>spt</c> pode ser chamada.</summary>
    public async Task<BksResult<bool>> CheckAsync<TIn>(
        ExecutionRequest<TIn> request, string? linked, CatalogEntry row, string tenant, CancellationToken ct)
    {
        if (linked is null || request.Original is not { } original)
        {
            return BksResult<bool>.Failure(TransactionErrors.ReversalRouteMismatch(request.Code));
        }

        if (!string.Equals(original.TransactionCode, linked, StringComparison.Ordinal))
        {
            return BksResult<bool>.Failure(TransactionErrors.ReversalOfOtherCode(request.Code, linked));
        }

        var read = await log.ReadAsync(tenant, original.TransactionSeqLogId, ct).ConfigureAwait(false);
        if (!read.IsSuccess)
        {
            return BksResult<bool>.Failure(read.Errors);
        }

        var refusal = RefusalOf(read.Value, linked, original.TransactionSeqLogId);
        if (refusal is not null && !await AnsweredByKeyAsync(request, row, refusal, tenant, ct).ConfigureAwait(false))
        {
            return BksResult<bool>.Failure(refusal);
        }

        return row.UsesIdempotency && string.IsNullOrWhiteSpace(request.IdempotencyKey)
            ? BksResult<bool>.Failure(TransactionErrors.KeyRequired(request.Code))
            : BksResult<bool>.Success(true);
    }

    /// <summary>A recusa da original: ausente ou de outro código, estorno, não confirmada, ou já estornada, nessa ordem.</summary>
    public static BksError? RefusalOf(RecordedTransaction? line, string code, long id)
    {
        var refusal = line switch
        {
            null => BksErrorCodes.ReversalOriginalNotFound,
            _ when line.TransactionCode != code => BksErrorCodes.ReversalOriginalNotFound,
            { ReversalOf: not null } => BksErrorCodes.ReversalOriginalIsReversal,
            { Confirmed: false } => BksErrorCodes.ReversalOriginalNotConfirmed,
            { Reversed: true } => BksErrorCodes.ReversalOriginalAlreadyReversed,
            _ => 0,
        };
        return refusal == 0 ? null : TransactionErrors.ReversalOriginal(refusal, id);
    }

    /// <summary>Verdadeiro quando a original já estornada é a deste código sob a chave do reenvio, que a etapa da chave responde.</summary>
    private async Task<bool> AnsweredByKeyAsync<TIn>(
        ExecutionRequest<TIn> request, CatalogEntry row, BksError refusal, string tenant, CancellationToken ct)
    {
        if (refusal.Code != BksErrorCodes.ReversalOriginalAlreadyReversed || !row.UsesIdempotency || string.IsNullOrWhiteSpace(request.IdempotencyKey))
        {
            return false;
        }

        var found = await log.ReadByKeyAsync(tenant, request.Identity.Channel, request.IdempotencyKey, ct).ConfigureAwait(false);
        return found.IsSuccess && found.Value!.Log is { } line
            && line.TransactionCode == request.Code && line.ReversalOf == request.Original!.Value.TransactionSeqLogId;
    }
}
