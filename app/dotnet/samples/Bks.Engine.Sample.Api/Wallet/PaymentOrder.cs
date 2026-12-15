using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>A mensagem do pagamento à <c>spt</c>, que o log grava como entrada do <c>Execute</c>.</summary>
public sealed record PaymentOrder(
    [property: JsonPropertyName("account_id")] string AccountId,
    [property: JsonPropertyName("amount")] decimal Amount)
{
    /// <summary>A ordem montada do pedido do cliente.</summary>
    public static PaymentOrder From(PaymentInput input) => new(input.AccountId, input.Amount);
}
