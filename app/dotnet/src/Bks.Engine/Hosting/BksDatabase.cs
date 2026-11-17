namespace Bks.Engine.Hosting;

/// <summary>Banco em que o motor roda; escolhe a implementação interna daquele banco.</summary>
public enum BksDatabase
{
    /// <summary>PostgreSQL, Supabase inclusive.</summary>
    PostgreSql = 0,
}
