namespace Bks.Engine.Sample.Api.Transactions;

/// <summary>Se a rota lê a chave de idempotência do cabeçalho <c>Idempotency-Key</c>.</summary>
public enum KeyRule
{
    /// <summary>A consulta: a rota não lê o cabeçalho.</summary>
    None = 0,

    /// <summary>A transação que grava: a rota passa o cabeçalho, e o motor recusa a chave ausente.</summary>
    Required = 1,
}
