namespace Bks.Engine.Internal.Ports;

/// <summary>Política de conexão do banco da chave.</summary>
internal interface IConnectionPolicy
{
    bool Accepts(string connectionString);
}
