namespace Bks.Engine.Internal.Pipeline;

/// <summary>Como o consumidor registrou o cache de idempotência.</summary>
internal sealed record IdempotencyCacheRegistration(bool Critical);
