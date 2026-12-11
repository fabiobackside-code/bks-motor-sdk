namespace Bks.Engine.Sessions.Transactions;

/// <summary>O modo em que a transação corre.</summary>
public enum BksExecutionMode
{
    /// <summary>Valida, aplica a regra, executa e confirma.</summary>
    Complete = 0,

    /// <summary>Valida, aplica a regra e executa; a decisão vem depois.</summary>
    Pending = 1,

    /// <summary>Confirma a transação pendente.</summary>
    ConfirmPending = 2,

    /// <summary>Cancela a transação pendente.</summary>
    CancelPending = 3,

    /// <summary>Estorna uma transação confirmada: executa e confirma numa requisição.</summary>
    Reverse = 4,

    /// <summary>Avalia a transação até a regra, sem gravar nada.</summary>
    Evaluate = 5,
}
