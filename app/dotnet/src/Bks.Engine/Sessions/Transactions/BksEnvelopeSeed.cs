namespace Bks.Engine.Sessions.Transactions;

/// <summary>O que o motor entrega à fábrica do envelope: o contexto da transação e o código.</summary>
/// <param name="Context">O contexto da transação.</param>
/// <param name="Code">O código da transação registrado.</param>
public readonly record struct BksEnvelopeSeed(BksTransactionContext Context, string Code);
