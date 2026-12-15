using System;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Sql;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Database.PostgreSql.AdapterTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Internal.Database.PostgreSql;

[Collection(PostgreSqlCollection.Name)]
public sealed class ConnectionLifetimeTests(PostgreSqlFixture fixture)
{
    private readonly AdapterTestKit _kit = new(fixture);

    [Fact]
    public async Task Dispose_ClosesTheSessionConnection_AndReturnsItToThePool()
    {
        var application = $"bks-44-{Guid.NewGuid():N}"[..30];
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database);
        var connectionString = _kit.EngineConnectionString(database, application);
        using var engine = EngineOver(connectionString);
        var session = await OpenAsync(engine);

        var result = await session.ExecuteAsync<NoteInput, NoteOutput>(Note, Hello, "k-44", TestContext.Current.CancellationToken);
        Assert.True(result.IsSuccess);
        Assert.True(session.Connection.IsOpen);

        await session.DisposeAsync();

        Assert.False(session.Connection.IsOpen);
        Assert.Equal(1L, await SqlTestKit.ScalarAsync<long>(database, $"""
            SELECT count(*) FROM pg_stat_activity WHERE application_name = '{application}' AND state = 'idle'
            """));
        NpgsqlConnection.ClearPool(new NpgsqlConnection(connectionString));
    }
}
