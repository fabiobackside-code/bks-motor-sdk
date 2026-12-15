using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>Estorna o pagamento: a <c>spt</c> devolve o valor ao saldo e marca a original.</summary>
public sealed class PaymentReversalExecutor : BksTransactionalExecutor<PaymentReversalEnvelope, PaymentRefunded, PaymentRefunded>
{
    /// <summary>Devolve a validação como veio: a conferência da original é do motor e da <c>spt</c>.</summary>
    protected override Task<BksResult<PaymentRefunded>> ApplyRuleAsync(
        PaymentReversalEnvelope envelope, PaymentRefunded validation, CancellationToken ct) =>
        Task.FromResult(BksResult<PaymentRefunded>.Success(validation));
}
