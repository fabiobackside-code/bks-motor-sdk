using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using NJsonSchema;
using NJsonSchema.Validation;

namespace Bks.Engine.Domain.Core.Catalog;

/// <summary>O layout do catálogo: confere o JSON e tira os campos sensíveis.</summary>
internal sealed class Layout
{
    private const string SensitiveMark = "x-sensitive";
    private readonly JsonSchema schema;

    private Layout(JsonSchema schema) => this.schema = schema;

    public static async Task<Layout> ReadAsync(string json, CancellationToken ct) =>
        new(await JsonSchema.FromJsonAsync(json, ct).ConfigureAwait(false));

    /// <summary>Um erro por campo, sem o valor recebido. O campo opcional que chega nulo conta como ausente.</summary>
    public IReadOnlyList<BksError> Check(BksPayload payload) => payload.IsObject
        ? [.. schema.Validate(WithoutOptionalNulls(payload.Json)).Select(ToError)]
        : [BksError.Engine(BksErrorCodes.InputNotJson, "O corpo precisa ser um objeto JSON.")];

    public string WithoutSensitive(string json)
    {
        var node = JsonNode.Parse(json);
        Strip(node, schema);
        return node?.ToJsonString() ?? "{}";
    }

    /// <summary>Os valores dos campos sensíveis, pelo caminho, em ordem de caminho; vazio quando o layout não os tem.</summary>
    public IReadOnlyList<(string Path, string Value)> SensitiveValues(string json)
    {
        var found = new List<(string Path, string Value)>();
        Collect(JsonNode.Parse(json), schema, string.Empty, found);
        return [.. found.OrderBy(static item => item.Path, StringComparer.Ordinal)];
    }

    /// <summary>Se o layout declara algum campo sensível.</summary>
    public bool HasSensitive => Declares(schema);

    private string WithoutOptionalNulls(string json)
    {
        var fields = JsonNode.Parse(json)!.AsObject();
        var required = schema.ActualSchema.RequiredProperties;
        var nulls = fields.Where(pair => pair.Value is null && !required.Contains(pair.Key)).Select(static pair => pair.Key).ToArray();
        foreach (var name in nulls)
        {
            fields.Remove(name);
        }

        return fields.ToJsonString();
    }

    private static void Strip(JsonNode? node, JsonSchema schema)
    {
        var actual = schema.ActualSchema;
        if (node is JsonObject fields)
        {
            foreach (var (name, property) in actual.ActualProperties)
            {
                if (IsSensitive(property) || IsSensitive(property.ActualSchema))
                {
                    fields.Remove(name);
                }
                else
                {
                    Strip(fields[name], property);
                }
            }
        }
        else if (node is JsonArray items && actual.Item is { } itemSchema)
        {
            foreach (var item in items)
            {
                Strip(item, itemSchema);
            }
        }
    }

    private static void Collect(JsonNode? node, JsonSchema schema, string path, List<(string Path, string Value)> found)
    {
        var actual = schema.ActualSchema;
        if (node is JsonObject fields)
        {
            foreach (var (name, property) in actual.ActualProperties)
            {
                var at = path.Length == 0 ? name : $"{path}.{name}";
                if (IsSensitive(property) || IsSensitive(property.ActualSchema))
                {
                    found.Add((at, fields[name]?.ToJsonString() ?? "null"));
                }
                else
                {
                    Collect(fields[name], property, at, found);
                }
            }
        }
        else if (node is JsonArray items && actual.Item is { } itemSchema)
        {
            for (var index = 0; index < items.Count; index++)
            {
                Collect(items[index], itemSchema, $"{path}[{index}]", found);
            }
        }
    }

    private static bool Declares(JsonSchema schema)
    {
        var actual = schema.ActualSchema;
        return actual.ActualProperties.Values.Any(static property => IsSensitive(property) || IsSensitive(property.ActualSchema) || Declares(property))
            || (actual.Item is { } item && Declares(item));
    }

    private static bool IsSensitive(JsonSchema schema) =>
        schema.ExtensionData?.TryGetValue(SensitiveMark, out var mark) == true && mark is true;

    private static BksError ToError(ValidationError error)
    {
        var field = error.Path?.TrimStart('#', '/');
        var (code, message) = error.Kind switch
        {
            ValidationErrorKind.PropertyRequired => (BksErrorCodes.InputRequired, "O campo é obrigatório."),
            ValidationErrorKind.NoAdditionalPropertiesAllowed => (BksErrorCodes.InputUnknownField, "O campo não existe no layout."),
            ValidationErrorKind.StringTooLong => (BksErrorCodes.InputTooLong, "O texto passa do tamanho do layout."),
            _ when error.Kind.ToString().EndsWith("Expected", StringComparison.Ordinal) => (BksErrorCodes.InputWrongType, "O tipo é diferente do layout."),
            _ => (BksErrorCodes.InputInvalid, "O campo não atende ao layout."),
        };
        return BksError.Engine(code, message, field);
    }
}
