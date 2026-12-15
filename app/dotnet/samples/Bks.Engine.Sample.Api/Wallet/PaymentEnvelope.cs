using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>O envelope do pagamento, montado do pedido na execução e da ordem gravada na decisão.</summary>
public sealed class PaymentEnvelope(BksEnvelopeSeed seed, PaymentOrder order) : BksTransactionEnvelope<PaymentReserved>(seed)
{
    /// <summary>A ordem que vai à <c>spt</c>.</summary>
    public PaymentOrder Order { get; } = order;

    /// <summary>A ordem vai à <c>spt</c> como está.</summary>
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(Order);

    /// <summary>O envelope da decisão, pela ordem que o <c>Execute</c> gravou; nulo sem ordem gravada.</summary>
    public static PaymentEnvelope? Rehydrate(BksEnvelopeSeed seed, BksRecordedExecution recorded) =>
        recorded.ReadInput<PaymentOrder>() is { } order ? new PaymentEnvelope(seed, order) : null;
}
