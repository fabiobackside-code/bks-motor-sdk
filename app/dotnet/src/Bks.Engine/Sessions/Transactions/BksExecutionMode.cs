namespace Bks.Engine.Sessions.Transactions;

/// <summary>O modo em que a transação corre.</summary>
public enum BksExecutionMode
{
    /// <summary>Valida, aplica a regra, executa e confirma.</summary>
    Complete = 0,
}
