using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Bks.Engine.Domain.Core.Contracts;

/// <summary>A recusa de negócio como o log a guarda: um objeto, ou uma lista quando há mais de uma.</summary>
internal static class RefusalJson
{
    public static string Write(IReadOnlyList<BksError> errors) => errors.Count == 1
        ? ToNode(errors[0]).ToJsonString()
        : new JsonArray([.. errors.Select(ToNode)]).ToJsonString();

    public static IReadOnlyList<BksError> Read(string json) => JsonNode.Parse(json) is JsonArray items
        ? [.. items.Select(ToError)]
        : [ToError(JsonNode.Parse(json))];

    public static BksError ToError(JsonNode? node)
    {
        var fields = node as JsonObject;
        return new(BksErrorKind.Business, Text(fields, "code") ?? "BUSINESS.REFUSED", Text(fields, "message") ?? "A transação foi recusada.", Text(fields, "field"));
    }

    private static JsonNode ToNode(BksError error)
    {
        var node = new JsonObject { ["code"] = error.Code, ["message"] = error.Message };
        if (error.Field is not null)
        {
            node["field"] = error.Field;
        }

        return node;
    }

    private static string? Text(JsonObject? fields, string name) => fields?[name] is not JsonValue value
        ? null
        : value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : value.ToJsonString();
}
