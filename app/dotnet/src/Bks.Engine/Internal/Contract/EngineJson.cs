using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Bks.Engine.Internal.Contract;

/// <summary>As opções de JSON do motor, as mesmas para a mensagem da action, o tradutor da <c>spt</c> e o batimento.</summary>
internal static class EngineJson
{
    public static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web) { TypeInfoResolver = new DefaultJsonTypeInfoResolver() };
}
