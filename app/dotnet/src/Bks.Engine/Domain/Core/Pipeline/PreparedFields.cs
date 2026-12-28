using System.Text.Json;
using System.Text.Json.Nodes;

namespace Bks.Engine.Domain.Core.Pipeline;

/// <summary>Os campos preenchidos na preparação ficam fixos na decisão; só o que veio nulo pode ganhar valor.</summary>
internal static class PreparedFields
{
    /// <summary>O primeiro campo preenchido na preparação que a decisão mudou ou tirou; nulo quando nenhum.</summary>
    public static string? Changed(string preparedInput, string decisionInput)
    {
        var prepared = JsonNode.Parse(preparedInput) as JsonObject;
        var decision = JsonNode.Parse(decisionInput) as JsonObject;
        if (prepared is null || decision is null)
        {
            return null;
        }

        foreach (var (name, value) in prepared)
        {
            if (value is not null && !Same(value, decision[name]))
            {
                return name;
            }
        }

        return null;
    }

    private static bool Same(JsonNode left, JsonNode? right) => (left, right) switch
    {
        (_, null) => false,
        (JsonValue a, JsonValue b) when a.GetValueKind() == JsonValueKind.Number && b.GetValueKind() == JsonValueKind.Number =>
            a.GetValue<decimal>() == b.GetValue<decimal>(),
        _ => JsonNode.DeepEquals(left, right),
    };
}
