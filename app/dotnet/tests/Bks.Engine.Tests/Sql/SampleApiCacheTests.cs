using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Sample.Api.Gym;
using Bks.Engine.Sample.Api.Transactions;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Internal.Database.PostgreSql;
using Bks.Engine.Tests.Internal.Pipeline;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class SampleApiCacheTests(PostgreSqlFixture fixture)
{
    private const string Enabled = "Sample:IdempotencyCache:Enabled";

    private readonly SqlTestKit _kit = new(fixture);
    private readonly AdapterTestKit _adapter = new(fixture);

    [Fact]
    public void WithoutConfiguration_NoCacheIsRegistered()
    {
        var services = new ServiceCollection();

        services.AddSampleIdempotencyCache(Configuration([]));

        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(IBksIdempotencyCache));
    }

    [Fact]
    public async Task Enabled_TheSecondStudentWithTheSameKey_IsAnsweredByTheCache()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        using var engine = Engine(database, Configuration(new() { [Enabled] = "true" }));
        using var spans = new SampleApiSqlTests.ConcurrentSpans();
        var input = new StudentInput("Bia", new DateOnly(2000, 5, 10));

        var first = await CreateStudentAsync(engine, input, "k-s26");
        var second = await CreateStudentAsync(engine, input, "k-s26");

        Assert.True(first.IsSuccess, EndToEndTestKit.Errors(first));
        Assert.Equal(first.Value, second.Value);
        Assert.Equal(first.TransactionSeqLogId, second.TransactionSeqLogId);
        Assert.Single(spans.Stopped, span => span.OperationName == BksDiagnostics.IdempotencyCheckSpanName
            && Equals(span.GetTagItem(BksDiagnostics.IdempotencyKeyTag), "k-s26")
            && Equals(span.GetTagItem(BksDiagnostics.IdempotencyCacheOutcomeTag), BksDiagnostics.IdempotencyCacheHit));
    }

    private static async Task<BksResult<StudentCreated>> CreateStudentAsync(ServiceProvider engine, StudentInput input, string key)
    {
        var opened = await engine.GetRequiredService<IBksSessionFactory>()
            .OpenAsync(new BksRequestHeader("dev-1", "gym", "u-1", null, null, null), TestContext.Current.CancellationToken);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        var result = await session.ExecuteAsync<StudentInput, StudentCreated>(
            GymModule.StudentCreate, input, key, TestContext.Current.CancellationToken);
        InMemoryIdempotencyCache.WarmFrom(engine, session, GymModule.StudentCreate, key, result);
        return result;
    }

    private ServiceProvider Engine(NpgsqlConnection database, IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddBksEngine(new BksEngineOptions
        {
            TenantId = SampleApiSqlTests.SampleTenant,
            Secrets = new Dictionary<string, string> { ["ConnectionString"] = _adapter.EngineConnectionString(database) },
        });
        services.AddSingleton(TimeProvider.System);
        services.AddBksReferenceDateProvider<CalendarReferenceDate>();
        services.AddGym();
        services.AddSampleIdempotencyCache(configuration);
        return services.BuildServiceProvider();
    }

    private static IConfiguration Configuration(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
