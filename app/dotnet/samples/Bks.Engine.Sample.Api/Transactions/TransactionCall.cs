namespace Bks.Engine.Sample.Api.Transactions;

/// <summary>O que a rota entrega à sessão: o código, o canal do grupo, a entrada e a chave, quando a transação grava.</summary>
public sealed record TransactionCall<TIn>(string Code, string Channel, TIn Input, string? IdempotencyKey);
