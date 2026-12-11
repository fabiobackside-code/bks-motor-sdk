using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>Recusa o pagamento com recibo de valor não positivo antes da chave e do banco, como o pagamento.</summary>
public sealed class ReceiptPaymentValidation : BksValidationStep<ReceiptPaymentInput>
{
    /// <summary>Aceita o valor positivo; o resto recusa com <see cref="PaymentValidation.NonPositiveAmountCode"/>.</summary>
    protected override Task<BksResult<bool>> ValidateAsync(ReceiptPaymentInput input, CancellationToken ct) =>
        Task.FromResult(input.Amount > 0
            ? BksResult<bool>.Success(true)
            : BksResult<bool>.Failure(new BksError(
                BksErrorType.Business, BksErrorOrigin.Application, PaymentValidation.NonPositiveAmountCode, "O pagamento precisa de valor positivo.")));
}
