using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>O pagamento reservado, com o NSU que o identifica na decisão.</summary>
public sealed record PaymentReserved(
    [property: JsonPropertyName("transaction_id")] long TransactionSeqLogId,
    [property: JsonPropertyName("account_id")] string AccountId,
    [property: JsonPropertyName("amount")] decimal Amount);
