using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Bks.Engine.Domain.Core.Contracts;

/// <summary>O erro em JSON: o <c>pError</c> que a procedure devolve e o erro que o log guarda.</summary>
internal static class RefusalJson
{
    public static IReadOnlyList<BksError> Read(string json) => JsonNode.Parse(json) is JsonArray items
        ? [.. items.Select(FromLog)]
        : [FromLog(JsonNode.Parse(json))];

    /// <summary>O <c>pError</c> da procedure. Fora do contrato, o código fica 0, e o motor a recusa como defeito.</summary>
    public static BksError FromProcedure(JsonNode? node)
    {
        var fields = node as JsonObject;
        var code = fields?["code"] is JsonValue value && value.GetValueKind() == JsonValueKind.Number && value.TryGetValue(out int number) ? number : 0;
        return new(code, Text(fields, "tag") ?? string.Empty, BksErrorKind.Business, Text(fields, "description") ?? string.Empty, Text(fields, "field"));
    }

    /// <summary>A recusa vale só com código de 61000 a 69999, tag e descrição.</summary>
    public static bool FitsContract(BksError refusal) =>
        refusal.Kind == BksErrorKind.Business
        && refusal.Code is >= BksErrorCodes.ConsumerBusinessFirst and <= BksErrorCodes.ConsumerBusinessLast
        && !string.IsNullOrWhiteSpace(refusal.Tag) && !string.IsNullOrWhiteSpace(refusal.Description);

    private static BksError FromLog(JsonNode? node)
    {
        var fields = node as JsonObject;
        var code = fields?["code"]?.GetValue<int>() ?? BksErrorCodes.BusinessRefused;
        var kind = BksError.KindOf(code) ?? BksErrorKind.Business;
        return new(code, Text(fields, "tag") ?? BksErrorCodes.BusinessRefusedTag, kind, Text(fields, "description") ?? string.Empty,
            Text(fields, "field"), Text(fields, "source"), Text(fields, "stackTrace"));
    }

    private static string? Text(JsonObject? fields, string name) => fields?[name] is not JsonValue value
        ? null
        : value.GetValueKind() == JsonValueKind.String ? value.GetValue<string>() : value.ToJsonString();
}
