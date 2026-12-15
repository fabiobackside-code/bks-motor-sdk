using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Pipeline;
using NJsonSchema;

namespace Bks.Engine.Internal.Contract;

/// <summary>Lê o schema do catálogo uma vez por texto, também sob concorrência; nulo quando o texto não é schema.</summary>
internal sealed class SchemaReader
{
    private readonly ConcurrentDictionary<string, Lazy<Task<JsonSchema>>> _schemas = new(StringComparer.Ordinal);

    /// <summary>O schema do <paramref name="text"/>; nulo quando ele não se lê, com o tipo da exceção marcado no span.</summary>
    public async Task<JsonSchema?> ReadAsync(string text, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try
        {
            var reading = _schemas.GetOrAdd(text, key => new Lazy<Task<JsonSchema>>(() => JsonSchema.FromJsonAsync(key)));
            return await reading.Value.WaitAsync(ct).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            TransactionTelemetry.TagException(exception);
            return null;
        }
    }
}
