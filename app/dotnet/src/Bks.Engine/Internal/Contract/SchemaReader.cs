using System;
using System.Collections.Concurrent;
using NJsonSchema;

namespace Bks.Engine.Internal.Contract;

/// <summary>Lê o schema do catálogo uma vez por texto; nulo quando o texto não é schema.</summary>
internal sealed class SchemaReader
{
    private readonly ConcurrentDictionary<string, JsonSchema?> _schemas = new(StringComparer.Ordinal);

    public JsonSchema? Read(string text) => _schemas.GetOrAdd(text, Parse);

    private static JsonSchema? Parse(string text)
    {
        try
        {
            return JsonSchema.FromJsonAsync(text).GetAwaiter().GetResult();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return null;
        }
    }
}
