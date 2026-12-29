using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Bks.Engine;

/// <summary>O JSON de uma transação. JSON inválido ou com chave repetida não lança: a execução o recusa com <see cref="BksErrorCodes.InputNotJson"/>.</summary>
public sealed class BksPayload
{
    internal static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
    private static readonly JsonDocumentOptions Strict = new() { AllowDuplicateProperties = false };

    private BksPayload(string json, bool isObject) => (Json, IsObject) = (json, isObject);

    /// <summary>O texto JSON.</summary>
    public string Json { get; }

    internal bool IsObject { get; }

    /// <summary>Lê um texto JSON.</summary>
    public static BksPayload Parse(string? json)
    {
        try
        {
            using var document = JsonDocument.Parse(json ?? string.Empty, Strict);
            return new(json!, document.RootElement.ValueKind == JsonValueKind.Object);
        }
        catch (JsonException)
        {
            return new(json ?? string.Empty, false);
        }
    }

    /// <summary>Serializa um objeto com nomes em camelCase, sem os campos nulos.</summary>
    public static BksPayload From<T>(T value)
    {
        var node = JsonSerializer.SerializeToNode(value, Options);
        if (node is JsonObject fields)
        {
            foreach (var name in fields.Where(static field => field.Value is null).Select(static field => field.Key).ToArray())
            {
                fields.Remove(name);
            }
        }

        return Parse(node?.ToJsonString());
    }

    /// <summary>Converte para um tipo.</summary>
    public T? To<T>() => JsonSerializer.Deserialize<T>(Json, Options);

    /// <summary>Só o tamanho; o conteúdo pode ter dado sensível.</summary>
    public override string ToString() => $"BksPayload({Json.Length} caracteres)";
}
