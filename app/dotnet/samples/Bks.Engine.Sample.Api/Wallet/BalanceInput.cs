using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>A conta do saldo.</summary>
public sealed record BalanceInput([property: JsonPropertyName("account_id")] string AccountId);
