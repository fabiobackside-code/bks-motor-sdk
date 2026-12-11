using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>O envelope do pagamento com recibo; a <c>spt</c> lê a conta e o valor e ignora o pedido de falha.</summary>
public sealed class ReceiptPaymentEnvelope(BksEnvelopeSeed seed, ReceiptPaymentInput input) : BksTransactionEnvelope<PaymentReserved>(seed)
{
    /// <summary>O que o cliente mandou.</summary>
    public ReceiptPaymentInput Input { get; } = input;

    /// <summary>A entrada vai à <c>spt</c> como veio do cliente.</summary>
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(Input);
}
