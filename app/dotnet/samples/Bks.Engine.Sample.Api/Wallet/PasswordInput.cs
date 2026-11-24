using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>A conta e a senha a validar.</summary>
public sealed record PasswordInput([property: JsonPropertyName("account_id")] string AccountId, string Password);
