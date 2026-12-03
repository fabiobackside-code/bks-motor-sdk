namespace Bks.Engine.Sample.Api.Transactions;

/// <summary>A decisão que a rota toma sobre a transação pendente.</summary>
public enum Decision
{
    /// <summary>Confirmar a pendente.</summary>
    Confirm = 0,

    /// <summary>Cancelar a pendente.</summary>
    Cancel = 1,
}
