using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sql;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class RuleParityTests(PostgreSqlFixture fixture)
{
    private readonly EndToEndTestKit _kit = new(fixture);

    [Fact]
    public async Task Approved_ConfirmsInBothModes()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var app = await NoteAsync(engine, "olá", "k-63-app-ok", ParityApp);
        var spt = await NoteAsync(engine, "olá", "k-63-spt-ok", ParitySpt);

        Assert.True(app.IsSuccess, Errors(app));
        Assert.True(spt.IsSuccess, Errors(spt));
        Assert.Equal("C,2", await StateAsync(database, "k-63-app-ok"));
        Assert.Equal("C,2", await StateAsync(database, "k-63-spt-ok"));
        Assert.Equal(0, _kit.Parity.RuleCalls);
    }

    [Theory]
    [InlineData("recusar", 62207)]
    [InlineData("recusar-no-execute", 62208)]
    public async Task Refused_FailsTheKeyTheSameWayInBothModes(string text, int code)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var app = await NoteAsync(engine, text, $"k-63-app-{code}", ParityApp);
        var spt = await NoteAsync(engine, text, $"k-63-spt-{code}", ParitySpt);

        AssertRefused(app, code);
        AssertRefused(spt, code);
        Assert.Equal($"-,3,{code}", await StateAsync(database, $"k-63-app-{code}"));
        Assert.Equal($"-,3,{code}", await StateAsync(database, $"k-63-spt-{code}"));
        Assert.DoesNotContain(24, _kit.Calls.Masks);
        Assert.DoesNotContain(8, _kit.Calls.Masks);
        Assert.Equal(0, _kit.Parity.RuleCalls);
    }

    private static void AssertRefused(BksResult<Created> result, int code)
    {
        var only = Assert.Single(result.Errors);
        Assert.Equal(BksErrorType.Business, only.Type);
        Assert.Equal(code, only.Code);
    }

    private static Task<string> StateAsync(NpgsqlConnection database, string key) =>
        SqlTestKit.ScalarAsync<string>(database, $"""
            SELECT concat_ws(',',
                       coalesce((SELECT l.status || CASE WHEN l.reversed_at IS NULL THEN '' ELSE 'R' END
                                   FROM bks.business_log AS l WHERE l.idempotency_key = '{key}'), '-'),
                       k.status, k.error ->> 'code')
              FROM bks.idempotency AS k WHERE k.idempotency_key = '{key}'
            """);
}
