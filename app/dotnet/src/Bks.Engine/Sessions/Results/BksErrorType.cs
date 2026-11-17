namespace Bks.Engine.Sessions.Results;

/// <summary>Natureza do erro.</summary>
public enum BksErrorType
{
    /// <summary>Entrada fora do contrato.</summary>
    Contract = 0,

    /// <summary>Falha da infraestrutura: banco, segredo, rede ou falha inesperada.</summary>
    Infrastructure = 1,

    /// <summary>Recusa de negócio, reportável ao cliente.</summary>
    Business = 2,

    /// <summary>Identidade ou autorização recusada.</summary>
    Security = 3,
}
