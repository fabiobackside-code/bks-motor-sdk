using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;

namespace Bks.Engine.Extensibility;

/// <summary>Cache de idempotência na frente do banco, que o motor só lê.</summary>
public interface IBksIdempotencyCache
{
    /// <summary>O desfecho final da chave; <c>null</c> quando o cache não a tem; falha quando o cache está fora do ar.</summary>
    Task<BksResult<BksIdempotencyEntry?>> FindAsync(BksIdempotencyLookup lookup, CancellationToken ct);
}
