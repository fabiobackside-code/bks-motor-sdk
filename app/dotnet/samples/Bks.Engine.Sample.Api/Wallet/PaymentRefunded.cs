using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>O valor devolvido ao saldo, com o NSU do estorno.</summary>
public sealed record PaymentRefunded(
    [property: JsonPropertyName("transaction_id")] long TransactionSeqLogId,
    [property: JsonPropertyName("account_id")] string AccountId,
    [property: JsonPropertyName("amount")] decimal Amount);
