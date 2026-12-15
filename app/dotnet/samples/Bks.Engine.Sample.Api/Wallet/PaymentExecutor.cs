using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>Paga pela carteira: a <c>spt</c> reserva no <c>Execute</c>, debita no <c>Confirm</c> e libera no <c>Cancel</c>.</summary>
public sealed class PaymentExecutor : BksTransactionalExecutor<PaymentEnvelope, PaymentReserved, PaymentReserved>
{
    /// <summary>Devolve a validação como veio: a regra do saldo livre é da <c>spt</c>.</summary>
    protected override Task<BksResult<PaymentReserved>> ApplyRuleAsync(PaymentEnvelope envelope, PaymentReserved validation, CancellationToken ct) =>
        Task.FromResult(BksResult<PaymentReserved>.Success(validation));
}
