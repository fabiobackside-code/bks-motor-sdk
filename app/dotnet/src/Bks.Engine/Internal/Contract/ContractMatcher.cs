using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using NJsonSchema;

namespace Bks.Engine.Internal.Contract;

/// <summary>O batimento pelo <c>NJsonSchema</c>: nomes como o serializador do motor os escreve, por comparação ordinal.</summary>
internal sealed class ContractMatcher(SchemaReader reader) : IContractMatcher
{
    public async Task<IReadOnlyList<BksError>> MatchAsync(string inputSchema, Type bodyType, CancellationToken ct)
    {
        var schema = await reader.ReadAsync(inputSchema, ct).ConfigureAwait(false);
        if (schema is null)
        {
            return [ContractErrors.UnreadableSchema()];
        }

        var expected = schema.ActualProperties.ToDictionary(pair => pair.Key, pair => pair.Value.ActualTypeSchema.Type, StringComparer.Ordinal);
        var written = WrittenProperties(bodyType);
        var divergences = expected.Keys.Where(name => !written.ContainsKey(name)).Select(name => $"falta {name}")
            .Concat(written.Keys.Where(name => !expected.ContainsKey(name)).Select(name => $"sobra {name}"))
            .Concat(expected.Where(pair => written.TryGetValue(pair.Key, out var type) && !Compatible(pair.Value, type))
                .Select(pair => $"tipo de {pair.Key}"))
            .ToList();

        return divergences.Count == 0 ? [] : [ContractErrors.BodyMismatch(string.Join(", ", divergences))];
    }

    private static Dictionary<string, Type> WrittenProperties(Type bodyType)
    {
        var info = JsonSerializerOptions.Web.GetTypeInfo(bodyType);
        return info.Kind == JsonTypeInfoKind.Object
            ? info.Properties.Where(property => property.Get is not null)
                .ToDictionary(property => property.Name, property => property.PropertyType, StringComparer.Ordinal)
            : new Dictionary<string, Type>(StringComparer.Ordinal);
    }

    private static bool Compatible(JsonObjectType declared, Type type)
    {
        if (declared == JsonObjectType.None)
        {
            return true;
        }

        var written = KindOf(Nullable.GetUnderlyingType(type) ?? type);
        return declared.HasFlag(written) || (written == JsonObjectType.Integer && declared.HasFlag(JsonObjectType.Number));
    }

    private static JsonObjectType KindOf(Type type) => type switch
    {
        _ when type == typeof(bool) => JsonObjectType.Boolean,
        _ when type.IsEnum || IsIntegral(type) => JsonObjectType.Integer,
        _ when type == typeof(float) || type == typeof(double) || type == typeof(decimal) => JsonObjectType.Number,
        _ when IsText(type) => JsonObjectType.String,
        _ when typeof(IEnumerable).IsAssignableFrom(type) && !IsMap(type) => JsonObjectType.Array,
        _ => JsonObjectType.Object,
    };

    private static bool IsIntegral(Type type) =>
        type == typeof(byte) || type == typeof(sbyte) || type == typeof(short) || type == typeof(ushort)
        || type == typeof(int) || type == typeof(uint) || type == typeof(long) || type == typeof(ulong);

    private static bool IsText(Type type) =>
        type == typeof(string) || type == typeof(char) || type == typeof(Guid) || type == typeof(Uri) || type == typeof(byte[])
        || type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(DateOnly) || type == typeof(TimeOnly)
        || type == typeof(TimeSpan);

    private static bool IsMap(Type type) => typeof(IDictionary).IsAssignableFrom(type)
        || type.GetInterfaces().Any(contract => contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IDictionary<,>));
}
