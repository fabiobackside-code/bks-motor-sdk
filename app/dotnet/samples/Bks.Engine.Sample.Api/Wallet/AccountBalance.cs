using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>O saldo da conta.</summary>
public sealed record AccountBalance([property: JsonPropertyName("account_id")] string AccountId, decimal Balance);
