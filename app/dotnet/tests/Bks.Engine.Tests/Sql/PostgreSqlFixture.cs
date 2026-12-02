using System.Threading.Tasks;
using Testcontainers.PostgreSql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

/// <summary>Um contêiner PostgreSQL para os testes SQL de uma execução da suíte.</summary>
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    public const string Image = "postgres:18-alpine";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image).Build();

    /// <summary>A string de conexão da base padrão do contêiner.</summary>
    public string ServerConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}

/// <summary>Os testes SQL dividem o contêiner e rodam numa coleção só.</summary>
[CollectionDefinition(Name)]
public sealed class PostgreSqlCollection : ICollectionFixture<PostgreSqlFixture>
{
    public const string Name = "PostgreSql";
}
