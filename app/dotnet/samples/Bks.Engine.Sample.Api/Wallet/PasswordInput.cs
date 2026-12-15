using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>A conta e a senha a validar; o texto do tipo não mostra a senha.</summary>
public sealed class PasswordInput(string accountId, string password)
{
    /// <summary>A conta da carteira.</summary>
    [JsonPropertyName("account_id")]
    public string AccountId { get; } = accountId;

    /// <summary>A senha em claro, só até a <c>spt</c> calcular o hash.</summary>
    public string Password { get; } = password;
}
