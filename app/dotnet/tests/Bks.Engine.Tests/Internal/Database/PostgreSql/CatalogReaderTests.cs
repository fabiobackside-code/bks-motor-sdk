using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Database.PostgreSql.AdapterTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Internal.Database.PostgreSql;

[Collection(PostgreSqlCollection.Name)]
public sealed class CatalogReaderTests(PostgreSqlFixture fixture)
{
    private const string AdapterNamespace = "Bks.Engine.Internal.Database.PostgreSql";

    private static readonly string[] DatabaseWords = ["Postgre", "Npgsql", "SqlServer", "Supabase", "Oracle", "MySql"];

    private readonly AdapterTestKit _kit = new(fixture);

    [Fact]
    public void WithoutTheDatabaseOption_ThePortsResolveThePostgreSqlAdapter()
    {
        using var engine = EngineOver("Host=localhost;Database=bks;Username=bks");
        using var scope = engine.CreateScope();

        Assert.Equal(AdapterNamespace, scope.ServiceProvider.GetRequiredService<ICatalogReader>().GetType().Namespace);
        Assert.Equal(AdapterNamespace, scope.ServiceProvider.GetRequiredService<ISptRunner>().GetType().Namespace);
        Assert.Equal(AdapterNamespace, scope.ServiceProvider.GetRequiredService<IIdempotencyStore>().GetType().Namespace);
    }

    [Fact]
    public void NoPublicTypeOutsideHosting_NamesADatabase()
    {
        var offenders = typeof(BksEngineOptions).Assembly.GetExportedTypes()
            .Where(type => type.Namespace != typeof(BksEngineOptions).Namespace)
            .SelectMany(type => type.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Select(member => $"{type.Name}.{member.Name}")
                .Prepend(type.Name))
            .Where(name => DatabaseWords.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public async Task ActiveRow_RunsTheNote()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database);
        using var engine = EngineOver(_kit.EngineConnectionString(database));

        var result = await RunAsync(engine, "k-17-active");

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(error => $"{error.Code} {error.Message}")));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InactiveOrMissingRow_Returns50101_WithoutCallingTheSpt(bool written)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        if (written)
        {
            await WriteCatalogAsync(database, active: false);
        }

        using var engine = EngineOver(_kit.EngineConnectionString(database));

        var result = await RunAsync(engine, "k-17-off");

        AssertFailure(result, BksErrorType.Infrastructure, 50101);
        Assert.Equal(0L, await WrittenRowsAsync(database));
    }

    [Fact]
    public async Task ReadsTheThreeColumns_AsWritten_InOneCommand()
    {
        const string NoKey = "SAMPLE.NOTE.NOKEY";
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, NoKey, writesLog: true, usesIdempotency: false, ruleInSpt: false);
        using var engine = EngineOver(_kit.EngineConnectionString(database));
        await using var session = await OpenAsync(engine);
        var reader = session.Services.GetRequiredService<ICatalogReader>();

        using var counter = new CommandCounter();
        var row = await reader.ReadAsync(NoKey, TestContext.Current.CancellationToken);
        var commands = counter.Commands;

        Assert.True(row.IsSuccess);
        Assert.True(row.Value!.WritesLog);
        Assert.False(row.Value.UsesIdempotency);
        Assert.False(row.Value.RuleInSpt);
        Assert.True(commands.Count == 1, string.Join(" | ", commands));
    }

    [Fact]
    public async Task ClosedPort_Returns50105_WithTheNetworkOrigin()
    {
        using var engine = EngineOver(ClosedPortConnectionString);

        var result = await RunAsync(engine, "k-e8");

        AssertFailure(result, BksErrorType.Infrastructure, 50105);
        Assert.Equal(BksErrorOrigin.Network, result.Errors[0].Origin);
    }
}
