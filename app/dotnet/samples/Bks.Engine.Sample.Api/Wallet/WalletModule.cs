using Bks.Engine.Hosting;
using Bks.Engine.Sample.Api.Transactions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>A carteira: validar senha, consultar saldo, pagar em duas fases, pagar com recibo e estornar o pagamento.</summary>
public static class WalletModule
{
    /// <summary>Validar a senha da conta.</summary>
    public const string PasswordValidate = "WALLET.PASSWORD.VALIDATE";

    /// <summary>Consultar o saldo da conta.</summary>
    public const string BalanceGet = "WALLET.BALANCE.GET";

    /// <summary>Pagar: reservar agora, debitar ou liberar na decisão.</summary>
    public const string Payment = "WALLET.PAYMENT";

    /// <summary>Estornar o pagamento confirmado: devolver o valor ao saldo.</summary>
    public const string PaymentReversal = "WALLET.PAYMENT.REVERSAL";

    /// <summary>Pagar em uma chamada e emitir o recibo, crítico: a falha do recibo desfaz o pagamento.</summary>
    public const string ReceiptPayment = "WALLET.PAYMENT.RECEIPT";

    private const string Channel = "wallet";

    /// <summary>Registra as transações do domínio.</summary>
    public static IServiceCollection AddWallet(this IServiceCollection services) =>
        services
            .AddBksTransaction<PasswordInput, PasswordEnvelope, PasswordCheck>(PasswordValidate, transaction => transaction
                .Envelope((seed, input) => new PasswordEnvelope(seed, input)).Executor<PasswordExecutor>())
            .AddBksTransaction<BalanceInput, BalanceEnvelope, AccountBalance>(BalanceGet, transaction => transaction
                .Envelope((seed, input) => new BalanceEnvelope(seed, input)).Executor<BalanceExecutor>())
            .AddBksTransaction<PaymentInput, PaymentEnvelope, PaymentReserved>(Payment, transaction => transaction
                .Envelope((seed, input) => new PaymentEnvelope(seed, PaymentOrder.From(input)), PaymentEnvelope.Rehydrate)
                .Executor<PaymentExecutor>().Validation<PaymentValidation>().PostProcessing<PaymentNotification>(critical: false))
            .AddBksTransaction<ReceiptPaymentInput, ReceiptPaymentEnvelope, PaymentReserved>(ReceiptPayment, transaction => transaction
                .Envelope((seed, input) => new ReceiptPaymentEnvelope(seed, input)).Executor<ReceiptPaymentExecutor>()
                .Validation<ReceiptPaymentValidation>().PostProcessing<PaymentReceipt>(critical: true))
            .AddBksTransaction<PaymentReversalInput, PaymentReversalEnvelope, PaymentRefunded>(PaymentReversal, transaction => transaction
                .Envelope((seed, input) => new PaymentReversalEnvelope(seed, input)).Executor<PaymentReversalExecutor>()
                .Reverses(Payment));

    /// <summary>Mapeia um <c>POST</c> por transação no grupo <c>/wallet</c>.</summary>
    public static void MapWallet(this WebApplication app)
    {
        var group = app.MapGroup("/wallet");
        group.MapTransaction<PasswordInput, PasswordCheck>("/password/validate", Channel, PasswordValidate, KeyRule.None);
        group.MapTransaction<BalanceInput, AccountBalance>("/balance", Channel, BalanceGet, KeyRule.None);
        group.MapPendingTransaction<PaymentInput, PaymentReserved>("/payments", Channel, Payment);
        group.MapEvaluation<PaymentInput>("/payments/evaluate", Channel, Payment);
        group.MapDecision<PaymentReserved>("/payments/{id:long}/confirm", Channel, Payment, Decision.Confirm);
        group.MapDecision<PaymentReserved>("/payments/{id:long}/cancel", Channel, Payment, Decision.Cancel);
        group.MapReversal<PaymentReversalInput, PaymentRefunded>("/payments/{id:long}/reverse", Channel, PaymentReversal, Payment);
        group.MapRecovery("/payments/{id:long}", Channel, Payment);
        group.MapRecoveryByKey("/payments/by-key", Channel, Payment);
        group.MapCloseUnknown("/payments/close", Channel, Payment);
        group.MapTransaction<ReceiptPaymentInput, PaymentReserved>("/receipt-payments", Channel, ReceiptPayment, KeyRule.Required);
        group.MapRecoveryByKey("/receipt-payments/by-key", Channel, ReceiptPayment);
    }
}
