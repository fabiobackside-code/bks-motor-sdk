using System;
using System.Threading.Tasks;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Sql.SqlRoutines;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class RoutineDomainTests(PostgreSqlFixture fixture)
{
    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public Task SpxIdempotency_RejectsStatusSeven() =>
        AssertOutOfDomainAsync("spx_idempotency", connection => WriteKeyAsync(connection, "k-1", 7));

    [Fact]
    public Task SpxLogTransaction_RejectsStageThree() =>
        AssertOutOfDomainAsync("spx_log_transaction", connection => LogAsync(connection, new LogCall(3, ExecuteRegister, "k-1", Input: "{}")));

    [Fact]
    public Task SpxLogTransaction_RejectsTwoTransitionBits() =>
        AssertOutOfDomainAsync("spx_log_transaction", connection => LogAsync(connection, new LogCall(1, Execute | Confirm, "k-1", Input: "{}")));

    [Fact]
    public Task SpxLogTransaction_RejectsNoTransitionBit() =>
        AssertOutOfDomainAsync("spx_log_transaction", connection => LogAsync(connection, new LogCall(1, Register, "k-1", Input: "{}")));

    private async Task AssertOutOfDomainAsync(string routine, Func<NpgsqlConnection, Task> call)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var exception = await Assert.ThrowsAsync<PostgresException>(() => call(connection));

        Assert.Equal(PostgresErrorCodes.InvalidParameterValue, exception.SqlState);
        Assert.Contains(routine, exception.MessageText, StringComparison.Ordinal);
    }
}
