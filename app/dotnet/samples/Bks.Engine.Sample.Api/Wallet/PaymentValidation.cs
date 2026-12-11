using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>Recusa o pagamento de valor não positivo antes da chave e do banco.</summary>
public sealed class PaymentValidation : BksValidationStep<PaymentInput>
{
    /// <summary>O código da recusa do valor não positivo, dado pela validação.</summary>
    public const int NonPositiveAmountCode = 62106;

    /// <summary>Aceita o valor positivo; o resto recusa com <see cref="NonPositiveAmountCode"/>.</summary>
    protected override Task<BksResult<bool>> ValidateAsync(PaymentInput input, CancellationToken ct) =>
        Task.FromResult(input.Amount > 0
            ? BksResult<bool>.Success(true)
            : BksResult<bool>.Failure(new BksError(
                BksErrorType.Business, BksErrorOrigin.Application, NonPositiveAmountCode, "O pagamento precisa de valor positivo.")));
}
