using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>O envelope do estorno do pagamento.</summary>
public sealed class PaymentReversalEnvelope(BksEnvelopeSeed seed, PaymentReversalInput input)
    : BksTransactionEnvelope<PaymentRefunded>(seed)
{
    /// <summary>O que o cliente mandou.</summary>
    public PaymentReversalInput Input { get; } = input;

    /// <summary>A entrada vai à <c>spt</c> como veio do cliente.</summary>
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(Input);
}
