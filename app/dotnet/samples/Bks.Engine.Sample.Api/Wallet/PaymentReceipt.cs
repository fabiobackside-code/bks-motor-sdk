using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>O pós-processamento crítico do pagamento com recibo: falha quando a entrada pede, e o motor desfaz o pagamento.</summary>
public sealed class PaymentReceipt : BksPostProcessingStep<ReceiptPaymentEnvelope, PaymentReserved>
{
    /// <summary>O código da falha do recibo.</summary>
    public const int ReceiptFailedCode = 62107;

    /// <summary>Emite o recibo do pagamento confirmado; com <c>fail_receipt</c>, recusa com <see cref="ReceiptFailedCode"/>.</summary>
    protected override Task<BksResult<bool>> ProcessAsync(
        ReceiptPaymentEnvelope envelope, BksResult<PaymentReserved> outcome, BksPendingDecision<PaymentReserved> decision, CancellationToken ct) =>
        Task.FromResult(envelope.Input.FailReceipt
            ? BksResult<bool>.Failure(new BksError(
                BksErrorType.Business, BksErrorOrigin.Application, ReceiptFailedCode, "O recibo do pagamento não pôde ser emitido."))
            : BksResult<bool>.Success(true));
}
