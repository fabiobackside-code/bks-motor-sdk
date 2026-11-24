using System;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sql;
using Xunit;
using static Bks.Engine.Tests.Internal.Database.PostgreSql.AdapterTestKit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Internal.Database.PostgreSql;

[Collection(PostgreSqlCollection.Name)]
public sealed class ErrorMappingTests(PostgreSqlFixture fixture)
{
    private const string Business59000 = "TEST.BUSINESS.59000";
    private const string Raise = "TEST.RAISE";

    private readonly AdapterTestKit _kit = new(fixture);

    [Theory]
    [InlineData("spt_sample_note")]
    [InlineData("bks_sample.spt_sample_note; DROP TABLE x")]
    [InlineData("Bks_Sample.SptSampleNote")]
    public async Task SptNameOutOfTheForm_Returns50102_AndWritesNothing(string sptName)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, sptName: sptName);
        using var engine = EngineOver(_kit.EngineConnectionString(database));

        var result = await RunAsync(engine, "k-18");

        AssertFailure(result, BksErrorType.Infrastructure, 50102);
        Assert.Equal(0L, await WrittenRowsAsync(database));
    }

    [Fact]
    public async Task MissingProcedure_Returns50103_WithItsName()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, sptName: "bks_sample.spt_missing");
        using var engine = EngineOver(_kit.EngineConnectionString(database));

        var result = await RunAsync(engine, "k-38");

        AssertFailure(result, BksErrorType.Infrastructure, 50103);
        Assert.Contains("bks_sample.spt_missing", result.Errors[0].Message, StringComparison.Ordinal);
        Assert.Equal(0L, await WrittenRowsAsync(database));
    }

    [Fact]
    public async Task DeclaredBusiness_KeepsTheTypeAndTheOrigin_WithoutTheDefaultBusiness()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, Business59000, "bks_test.spt_test_business_59000");
        using var engine = EngineOver(_kit.EngineConnectionString(database), services => services.AddBksTransactionOf(Business59000));

        var result = await RunAsync(engine, "k-40-business", Business59000);

        Assert.False(result.IsSuccess);
        Assert.Equal(BksErrorType.Business, result.Errors[0].Type);
        Assert.Equal(59000, result.Errors[0].Code);
        Assert.Equal(BksErrorOrigin.SqlBusiness, result.Errors[0].Origin);
        Assert.DoesNotContain(result.Errors, error => error.Code == 60999);
    }

    [Fact]
    public async Task UnexpectedException_Is50500_FromTheTransaction_WithoutTheDatabaseMessage()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        await WriteCatalogAsync(database, Raise, "bks_test.spt_test_raise");
        using var engine = EngineOver(_kit.EngineConnectionString(database), services => services.AddBksTransactionOf(Raise));

        var result = await RunAsync(engine, "k-40-raise", Raise);

        AssertFailure(result, BksErrorType.Infrastructure, 50500);
        Assert.Equal(BksErrorOrigin.SqlTransaction, result.Errors[0].Origin);
        Assert.All(result.Errors, error => Assert.DoesNotContain("falha sem p_status", error.Message, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ClosedPort_Returns50105_FromTheNetwork()
    {
        using var engine = EngineOver(ClosedPortConnectionString);

        var result = await RunAsync(engine, "k-40-network");

        AssertFailure(result, BksErrorType.Infrastructure, 50105);
        Assert.Equal(BksErrorOrigin.Network, result.Errors[0].Origin);
    }
}
