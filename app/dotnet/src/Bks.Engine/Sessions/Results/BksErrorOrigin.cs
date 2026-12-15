namespace Bks.Engine.Sessions.Results;

/// <summary>Origem do erro.</summary>
public enum BksErrorOrigin
{
    /// <summary>O próprio motor.</summary>
    Engine = 0,

    /// <summary>O runtime do banco, fora da procedure.</summary>
    SqlRuntime = 1,

    /// <summary>A transação do banco.</summary>
    SqlTransaction = 2,

    /// <summary>A regra de negócio da procedure.</summary>
    SqlBusiness = 3,

    /// <summary>A rede até o banco.</summary>
    Network = 4,

    /// <summary>O código do consumidor, como a recusa da regra.</summary>
    Application = 5,
}
