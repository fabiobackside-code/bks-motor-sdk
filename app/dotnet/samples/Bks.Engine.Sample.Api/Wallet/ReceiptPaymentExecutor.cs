using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>Paga pela mesma <c>spt</c> do pagamento, em uma chamada: reserva no <c>Execute</c> e debita no <c>Confirm</c>.</summary>
public sealed class ReceiptPaymentExecutor : BksTransactionalExecutor<ReceiptPaymentEnvelope, PaymentReserved, PaymentReserved>
{
    /// <summary>Devolve a validação como veio: a regra do saldo livre é da <c>spt</c>.</summary>
    protected override Task<BksResult<PaymentReserved>> ApplyRuleAsync(
        ReceiptPaymentEnvelope envelope, PaymentReserved validation, CancellationToken ct) =>
        Task.FromResult(BksResult<PaymentReserved>.Success(validation));
}
