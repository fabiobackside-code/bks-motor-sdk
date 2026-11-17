using System.Threading.Tasks;
using Testcontainers.PostgreSql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

/// <summary>One PostgreSQL container for the SQL tests of a suite run.</summary>
public sealed class PostgreSqlFixture : IAsyncLifetime
{
    public const string Image = "postgres:18-alpine";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder(Image).Build();

    /// <summary>Connection string of the container's default database.</summary>
    public string ServerConnectionString => _container.GetConnectionString();

    public async ValueTask InitializeAsync() => await _container.StartAsync();

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}

/// <summary>The SQL tests share the container and run in one collection.</summary>
[CollectionDefinition(Name)]
public sealed class PostgreSqlCollection : ICollectionFixture<PostgreSqlFixture>
{
    public const string Name = "PostgreSql";
}
