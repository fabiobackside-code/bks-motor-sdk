using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>O pagamento com recibo: a conta, o valor e o pedido de falha do recibo, para demonstrar o estorno automático.</summary>
public sealed record ReceiptPaymentInput(
    [property: JsonPropertyName("account_id")] string AccountId,
    [property: JsonPropertyName("amount")] decimal Amount,
    [property: JsonPropertyName("fail_receipt")] bool FailReceipt = false);
