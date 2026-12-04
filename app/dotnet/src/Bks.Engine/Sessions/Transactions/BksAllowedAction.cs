namespace Bks.Engine.Sessions.Transactions;

/// <summary>O que o consumidor pode fazer com a transação no estado em que ela está.</summary>
public enum BksAllowedAction
{
    /// <summary>Confirmar a transação executada.</summary>
    Confirm = 1,

    /// <summary>Cancelar a transação executada.</summary>
    Cancel = 2,

    /// <summary>Estornar a transação confirmada.</summary>
    Reverse = 3,

    /// <summary>Encerrar a chave de uma execução de desfecho desconhecido.</summary>
    Close = 4,
}
