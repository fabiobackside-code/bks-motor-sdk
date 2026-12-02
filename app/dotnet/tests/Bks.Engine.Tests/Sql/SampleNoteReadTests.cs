using System.Threading.Tasks;
using Xunit;
using static Bks.Engine.Tests.Sql.SqlRoutines;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class SampleNoteReadTests(PostgreSqlFixture fixture)
{
    private const string Read = "bks_sample.spt_sample_note_read";

    private readonly SqlTestKit _kit = new(fixture);

    [Theory]
    [InlineData("""{"transaction_id": 0, "error": {"type": "Business", "code": 62905, "message": "m", "source": "s"}}""", 62905)]
    [InlineData("""{"transaction_id": 0}""", 60999)]
    public async Task Cancel_ConcludesTheKey_WithThePayloadError_WhenPresent(string payload, int code)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await WriteKeyAsync(connection, "k-95-930", 1);
        var executed = await SptAsync(connection, Read, ExecuteRegister, "k-95-930", """{"transaction_id": 0}""");

        var cancelled = await SptAsync(connection, Read, CancelRegister, "k-95-930", payload, (long)executed["p_transaction_id"]!);

        Assert.Equal(0, cancelled["p_status"]);
        Assert.Equal("3|" + code, await SqlTestKit.ScalarAsync<string>(connection,
            "SELECT status || '|' || (error ->> 'code') FROM bks.idempotency WHERE idempotency_key = 'k-95-930'"));
    }
}
