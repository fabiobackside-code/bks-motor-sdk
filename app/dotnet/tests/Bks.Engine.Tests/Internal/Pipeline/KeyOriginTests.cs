using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Sql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.EndToEndTestKit;

namespace Bks.Engine.Tests.Internal.Pipeline;

[Collection(PostgreSqlCollection.Name)]
public sealed class KeyOriginTests(PostgreSqlFixture fixture)
{
    private readonly EndToEndTestKit _kit = new(fixture);

    [Theory]
    [InlineData(RefusingRule, "k-109-rule", nameof(BksErrorOrigin.Application))]
    [InlineData(ExecuteFails, "k-109-spt", nameof(BksErrorOrigin.SqlBusiness))]
    public async Task FailureBeforeTheExecuteCommit_RecordsTheOrigin(string code, string key, string origin)
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", key, code);

        Assert.False(result.IsSuccess);
        Assert.Equal(origin, await KeyErrorOriginAsync(database, key));
    }

    [Fact]
    public async Task Compensation_RecordsTheOrigin_InTheKeyAndInTheCancel()
    {
        await using var database = await _kit.CreateDatabaseAsync();
        using var engine = _kit.Engine(database);

        var result = await NoteAsync(engine, "olá", "k-109-cancel", ThrowsAfterExecute);

        Assert.False(result.IsSuccess);
        Assert.Equal(nameof(BksErrorOrigin.Engine), await KeyErrorOriginAsync(database, "k-109-cancel"));
        Assert.Equal(nameof(BksErrorOrigin.Engine), await SqlTestKit.ScalarAsync<string>(database, $"""
            SELECT coalesce(info_cancel -> 'input' -> 'error' ->> 'origin', 'none')
              FROM bks.business_log WHERE transaction_id = {result.TransactionSeqLogId}
            """));
    }

    private static Task<string> KeyErrorOriginAsync(Npgsql.NpgsqlConnection database, string key) =>
        SqlTestKit.ScalarAsync<string>(database, $"""
            SELECT coalesce((SELECT error ->> 'origin' FROM bks.idempotency WHERE idempotency_key = '{key}'), 'none')
            """);
}
