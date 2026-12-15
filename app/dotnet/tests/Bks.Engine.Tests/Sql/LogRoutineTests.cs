using System.Threading.Tasks;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Sql.SqlRoutines;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class LogRoutineTests(PostgreSqlFixture fixture)
{
    private const string Output = """{"note_id": 7}""";

    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public async Task Execute_StageOneInsertsPendingRows_AndStageTwoWritesTheOutput()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var first = await ExecuteStageOneAsync(connection, "k-1", """{"text": "a"}""");
        var second = await ExecuteStageOneAsync(connection, "k-2", """{"text": "b"}""");

        Assert.True(second > first);
        Assert.Equal(2L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.business_log WHERE status = 'P'"));
        Assert.True(await ScalarAsync<bool>(connection,
            $$"""SELECT info_execute -> 'input' = '{"text": "a"}'::jsonb FROM bks.business_log WHERE transaction_id = {{first}}"""));

        await LogAsync(connection, new LogCall(2, ExecuteRegister, "k-1", TransactionSeqLogId: first, Output: Output));

        Assert.True(await ScalarAsync<bool>(connection,
            $$"""SELECT info_execute -> 'output' = '{"note_id": 7}'::jsonb FROM bks.business_log WHERE transaction_id = {{first}}"""));
    }

    [Fact]
    public async Task Confirm_MovesPendingToConfirmedOnce_AndConcludesTheKeyWithTheOutput()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await PendingWithKeyAsync(connection, "k-1");

        var first = await LogAsync(connection, new LogCall(1, ConfirmRegister, "k-1", TransactionSeqLogId: id, Input: "{}"));

        Assert.Equal(1, first["p_rows"]);
        Assert.Equal("C", await StatusAsync(connection, id));

        var second = await LogAsync(connection, new LogCall(1, ConfirmRegister, "k-1", TransactionSeqLogId: id, Input: "{}"));

        Assert.Equal(0, second["p_rows"]);
        Assert.Equal("C", await StatusAsync(connection, id));

        await LogAsync(connection, new LogCall(2, ConfirmRegister, "k-1", TransactionSeqLogId: id, Output: Output));

        Assert.True(await ScalarAsync<bool>(connection, $"SELECT completed_at IS NOT NULL FROM bks.business_log WHERE transaction_id = {id}"));
        Assert.Equal(2, await ScalarAsync<int>(connection, "SELECT status FROM bks.idempotency WHERE idempotency_key = 'k-1'"));
        Assert.True(await ScalarAsync<bool>(connection,
            """SELECT raw_data = '{"note_id": 7}'::jsonb FROM bks.idempotency WHERE idempotency_key = 'k-1'"""));
    }

    [Fact]
    public async Task Cancel_WithoutError_MarksTheRow_AndConcludesTheKeyWith60999()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await PendingWithKeyAsync(connection, "k-1");

        await LogAsync(connection, new LogCall(1, CancelRegister, "k-1", TransactionSeqLogId: id, Input: "{}"));
        await LogAsync(connection, new LogCall(2, CancelRegister, "k-1", TransactionSeqLogId: id, Output: "{}"));

        Assert.Equal("P", await StatusAsync(connection, id));
        Assert.True(await ScalarAsync<bool>(connection,
            $"SELECT reversed_at IS NOT NULL AND reversal_transaction_id IS NULL FROM bks.business_log WHERE transaction_id = {id}"));
        Assert.Equal(3, await ScalarAsync<int>(connection, "SELECT status FROM bks.idempotency WHERE idempotency_key = 'k-1'"));
        Assert.True(await ScalarAsync<bool>(connection, """
            SELECT error = '{"type": "Business", "code": 60999, "message": "A transação não foi executada", "source": "bks.spx_log_transaction"}'::jsonb
            FROM bks.idempotency WHERE idempotency_key = 'k-1'
            """));
    }

    [Fact]
    public async Task Cancel_WithError_ConcludesTheKeyWithTheGivenError()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await PendingWithKeyAsync(connection, "k-1");
        const string error = """{"type": "Business", "code": 60150, "message": "Nota recusada"}""";

        await LogAsync(connection, new LogCall(1, CancelRegister, "k-1", TransactionSeqLogId: id, Input: "{}"));
        await LogAsync(connection, new LogCall(2, CancelRegister, "k-1", TransactionSeqLogId: id, Output: "{}", Error: error));

        Assert.True(await ScalarAsync<bool>(connection,
            $"SELECT error = '{error}'::jsonb FROM bks.idempotency WHERE idempotency_key = 'k-1'"));
    }

    [Fact]
    public async Task MissingChannel_IsWrittenEmpty_AndTheKeyIsStillFound()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var row = await LogAsync(connection, new LogCall(1, ExecuteRegister, "k-1", Channel: null, Input: "{}"));
        await WriteKeyAsync(connection, "k-1", 1, transactionId: (long)row["p_transaction_id"]!, channel: null);

        Assert.Equal("", await ScalarAsync<string>(connection, "SELECT channel FROM bks.business_log WHERE idempotency_key = 'k-1'"));
        Assert.Equal("", await ScalarAsync<string>(connection, "SELECT channel FROM bks.idempotency WHERE idempotency_key = 'k-1'"));
        Assert.Equal(3, await ScalarAsync<int>(connection,
            "SELECT outcome FROM bks.fcn_idempotency(p_tenant_id => 'acme', p_channel => NULL, p_idempotency_key => 'k-1')"));
        Assert.Equal(true, (await RecoverAsync(connection, null, "k-1", channel: null))["p_found"]);
    }

    [Fact]
    public async Task Confirm_OfAMarkedRow_ChangesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await PendingWithKeyAsync(connection, "k-1");
        await LogAsync(connection, new LogCall(1, CancelRegister, "k-1", TransactionSeqLogId: id, Input: "{}"));

        var confirm = await LogAsync(connection, new LogCall(1, ConfirmRegister, "k-1", TransactionSeqLogId: id, Input: "{}"));

        Assert.Equal(0, confirm["p_rows"]);
        Assert.Equal("P", await StatusAsync(connection, id));
    }

    [Fact]
    public async Task SecondCancel_ChangesNeitherTheRowNorTheKey()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await PendingWithKeyAsync(connection, "k-1");
        await LogAsync(connection, new LogCall(1, CancelRegister, "k-1", TransactionSeqLogId: id, Input: "{}"));
        await LogAsync(connection, new LogCall(2, CancelRegister, "k-1", TransactionSeqLogId: id, Output: "{}"));
        var attempts = await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.idempotency_attempt WHERE idempotency_key = 'k-1'");

        var again = await LogAsync(connection, new LogCall(1, CancelRegister, "k-1", TransactionSeqLogId: id, Input: "{}"));

        Assert.Equal(0, again["p_rows"]);
        Assert.Equal(3, await ScalarAsync<int>(connection, "SELECT status FROM bks.idempotency WHERE idempotency_key = 'k-1'"));
        Assert.Equal(attempts, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.idempotency_attempt WHERE idempotency_key = 'k-1'"));
    }

    public static TheoryData<string, string?, int> CancelGuard => new()
    {
        { "P", "Executed", 1 },
        { "P", null, 1 },
        { "P", "Confirmed", 0 },
        { "C", "Confirmed", 1 },
        { "C", "Executed", 0 },
        { "C", null, 0 },
        { "C marcada", "Confirmed", 0 },
    };

    [Theory]
    [MemberData(nameof(CancelGuard))]
    public async Task Cancel_StageOne_MarksOnlyTheRowInTheExpectedStatus(string row, string? expected, int rows)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await RowInAsync(connection, row);
        var before = await RowStateAsync(connection, id);

        var cancel = await LogAsync(connection, new LogCall(1, CancelRegister, "k-1", TransactionSeqLogId: id, Input: "{}", ExpectedStatus: expected));

        Assert.Equal(rows, cancel["p_rows"]);
        var status = row == "P" ? "P" : "C";
        Assert.Equal(rows == 1 ? $"{status}|t|t" : before, await RowStateAsync(connection, id));
    }

    [Fact]
    public async Task Cancel_StageOne_WithAnInvalidExpectedStatus_Throws22023_AndChangesNothing()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await RowInAsync(connection, "C");
        var before = await RowStateAsync(connection, id);

        var exception = await Assert.ThrowsAsync<PostgresException>(() =>
            LogAsync(connection, new LogCall(1, CancelRegister, "k-1", TransactionSeqLogId: id, Input: "{}", ExpectedStatus: "Reversed")));

        Assert.Equal(PostgresErrorCodes.InvalidParameterValue, exception.SqlState);
        Assert.Equal(before, await RowStateAsync(connection, id));
    }

    [Fact]
    public async Task Cancel_OfTheConfirmed_WritesInfoCancel_KeepsCompletedAt_AndFailsTheKeyWithBothErrors()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await RowInAsync(connection, "C");
        var completedAt = await ScalarAsync<string>(connection, $"SELECT completed_at::text FROM bks.business_log WHERE transaction_id = {id}");

        await LogAsync(connection, new LogCall(1, CancelRegister, "k-1", TransactionSeqLogId: id, Input: "{}", ExpectedStatus: "Confirmed"));
        await LogAsync(connection, new LogCall(2, CancelRegister, "k-1", TransactionSeqLogId: id, Output: "{}", Error: BothErrors));

        Assert.Equal(completedAt, await ScalarAsync<string>(connection, $"SELECT completed_at::text FROM bks.business_log WHERE transaction_id = {id}"));
        Assert.True(await ScalarAsync<bool>(connection,
            $"SELECT info_cancel -> 'error' = '{BothErrors}'::jsonb FROM bks.business_log WHERE transaction_id = {id}"));
        Assert.True(await ScalarAsync<bool>(connection, $"""
            SELECT outcome = 2 AND error = '{BothErrors}'::jsonb
            FROM bks.fcn_idempotency(p_tenant_id => 'acme', p_channel => 'wallet', p_idempotency_key => 'k-1')
            """));
        Assert.Equal($"{CancelRegister}|3|50205", await ScalarAsync<string>(connection, """
            SELECT action || '|' || status || '|' || code FROM bks.idempotency_attempt
            WHERE idempotency_key = 'k-1' ORDER BY sequence DESC LIMIT 1
            """));
    }

    [Fact]
    public async Task LargeInput_IsWrittenAndReadWhole()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var blob = new string('x', 1024 * 1024);

        var id = await ExecuteStageOneAsync(connection, "k-1", $$"""{"blob": "{{blob}}"}""");

        Assert.Equal(blob.Length, await ScalarAsync<int>(connection,
            $"SELECT length(info_execute -> 'input' ->> 'blob') FROM bks.business_log WHERE transaction_id = {id}"));
    }

    [Fact]
    public async Task MissingReferenceDate_IsWrittenNull()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var row = await LogAsync(connection, new LogCall(1, ExecuteRegister, "k-1", Input: "{}", ReferenceDate: null));

        Assert.True(await ScalarAsync<bool>(connection,
            $"SELECT reference_date IS NULL FROM bks.business_log WHERE transaction_id = {(long)row["p_transaction_id"]!}"));
    }

    [Theory]
    [InlineData(null, """{"transaction_id": 7}""")]
    [InlineData("""{"receipt": "r-1"}""", """{"receipt": "r-1"}""")]
    public async Task Confirm_StageTwo_WritesTheConfirmOutput_OrTheExecuteOutput_AsRawData(string? output, string rawData)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await PendingWithKeyAsync(connection, "k-45");
        await LogAsync(connection, new LogCall(2, ExecuteRegister, "k-45", TransactionSeqLogId: id, Output: """{"transaction_id": 7}"""));
        await LogAsync(connection, new LogCall(1, ConfirmRegister, "k-45", TransactionSeqLogId: id, Input: "{}"));

        await LogAsync(connection, new LogCall(2, ConfirmRegister, "k-45", TransactionSeqLogId: id, Output: output));

        Assert.True(await ScalarAsync<bool>(connection,
            $"SELECT raw_data IS NOT DISTINCT FROM '{rawData}'::jsonb FROM bks.idempotency WHERE idempotency_key = 'k-45'"));
    }

    [Fact]
    public async Task ExecuteAndConfirm_WithoutKey_ConfirmTheRow_AndWriteNoKey()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await PendingWithoutKeyAsync(connection);

        await LogAsync(connection, new LogCall(2, ExecuteRegister, null, TransactionSeqLogId: id, Output: Output));
        await LogAsync(connection, new LogCall(1, ConfirmRegister, null, TransactionSeqLogId: id, Input: "{}"));
        await LogAsync(connection, new LogCall(2, ConfirmRegister, null, TransactionSeqLogId: id, Output: Output));

        Assert.Equal("C|t|t", await ScalarAsync<string>(connection, $"""
            SELECT status || '|' || (reversed_at IS NULL)::text::char || '|' || (idempotency_key IS NULL)::text::char
            FROM bks.business_log WHERE transaction_id = {id}
            """));
        Assert.Equal(0L, await KeyRowsAsync(connection));
    }

    [Fact]
    public async Task Cancel_WithoutKey_MarksTheRow_AndWritesNoKey()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        var id = await PendingWithoutKeyAsync(connection);

        await LogAsync(connection, new LogCall(1, CancelRegister, null, TransactionSeqLogId: id, Input: "{}"));
        await LogAsync(connection, new LogCall(2, CancelRegister, null, TransactionSeqLogId: id, Output: "{}"));

        Assert.True(await ScalarAsync<bool>(connection,
            $"SELECT reversed_at IS NOT NULL FROM bks.business_log WHERE transaction_id = {id}"));
        Assert.Equal(0L, await KeyRowsAsync(connection));
    }

    [Fact]
    public async Task TwoRowsWithoutKey_InTheSameTenantAndChannel_Coexist()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        await PendingWithoutKeyAsync(connection);
        await PendingWithoutKeyAsync(connection);

        Assert.Equal(2L, await ScalarAsync<long>(connection,
            "SELECT count(*) FROM bks.business_log WHERE tenant_id = 'acme' AND channel = 'wallet' AND idempotency_key IS NULL"));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    public async Task Execute_StageOne_WithAConcludedKey_InsertsNothing_AndReturnsRowsZero(short concluded)
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync(withSamples: true);
        await WriteKeyAsync(connection, "k-1", 1);
        await WriteKeyAsync(connection, "k-1", concluded, rawData: concluded == 2 ? Output : null, error: concluded == 3 ? """{"code": 60708}""" : null);
        var before = await SnapshotAsync(connection);

        var row = await LogAsync(connection, new LogCall(1, ExecuteRegister, "k-1", Input: "{}", ReferenceDate: ReferenceDate));

        Assert.Equal(0, row["p_rows"]);
        Assert.Equal(0L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.business_log"));
        Assert.Equal(before, await SnapshotAsync(connection));
    }

    [Fact]
    public async Task Execute_StageOne_WithAPendingKey_Inserts_AsToday()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(connection, "k-1", 1);

        var row = await LogAsync(connection, new LogCall(1, ExecuteRegister, "k-1", Input: "{}", ReferenceDate: ReferenceDate));

        Assert.Equal(1, row["p_rows"]);
        Assert.Equal(1L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.business_log WHERE idempotency_key = 'k-1'"));
    }

    [Fact]
    public async Task Execute_StageOne_WithoutKey_Inserts_AsToday()
    {
        await using var connection = await _kit.CreateInstalledDatabaseAsync();

        var row = await LogAsync(connection, new LogCall(1, ExecuteRegister, null, Input: "{}", ReferenceDate: ReferenceDate));

        Assert.Equal(1, row["p_rows"]);
        Assert.Equal(1L, await ScalarAsync<long>(connection, "SELECT count(*) FROM bks.business_log"));
    }

    [Fact]
    public async Task Execute_StageOne_WaitsForAKeyBeingConcluded_AndThenInsertsNothing()
    {
        await using var closer = await _kit.CreateInstalledDatabaseAsync();
        await WriteKeyAsync(closer, "k-1", 1);
        await using var late = await OpenSecondAsync(closer);
        await SqlTestKit.ExecuteAsync(closer, "BEGIN");
        await WriteKeyAsync(closer, "k-1", 3, error: """{"code": 60708}""");

        var stageOne = LogAsync(late, new LogCall(1, ExecuteRegister, "k-1", Input: "{}", ReferenceDate: ReferenceDate));
        var finishedEarly = await Task.WhenAny(stageOne, Task.Delay(1500, TestContext.Current.CancellationToken)) == stageOne;
        await SqlTestKit.ExecuteAsync(closer, "COMMIT");
        var row = await stageOne.WaitAsync(System.TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);

        Assert.False(finishedEarly, "a etapa 1 não esperou o lock da chave");
        Assert.Equal(0, row["p_rows"]);
        Assert.Equal(0L, await ScalarAsync<long>(closer, "SELECT count(*) FROM bks.business_log"));
    }

    private async Task<NpgsqlConnection> OpenSecondAsync(NpgsqlConnection first)
    {
        var builder = new NpgsqlConnectionStringBuilder(fixture.ServerConnectionString) { Database = first.Database, Pooling = false };
        var second = new NpgsqlConnection(builder.ConnectionString);
        await second.OpenAsync(TestContext.Current.CancellationToken);
        return second;
    }

    private static async Task<long> PendingWithoutKeyAsync(NpgsqlConnection connection)
    {
        var row = await LogAsync(connection, new LogCall(1, ExecuteRegister, null, Input: "{}", ReferenceDate: ReferenceDate));
        return (long)row["p_transaction_id"]!;
    }

    private static Task<long> KeyRowsAsync(NpgsqlConnection connection) => ScalarAsync<long>(connection,
        "SELECT (SELECT count(*) FROM bks.idempotency) + (SELECT count(*) FROM bks.idempotency_attempt)");

    private static async Task<long> PendingWithKeyAsync(NpgsqlConnection connection, string key)
    {
        var id = await ExecuteStageOneAsync(connection, key);
        await WriteKeyAsync(connection, key, 1, transactionId: id);
        return id;
    }

    private const string BothErrors = """
        [{"type": "Business", "code": 62902, "message": "o pós falhou", "source": "Application"},
         {"type": "Infrastructure", "code": 50205, "message": "o pós-processamento crítico falhou e a transação foi desfeita", "source": "Engine"}]
        """;

    private static async Task<long> RowInAsync(NpgsqlConnection connection, string row)
    {
        var id = await PendingWithKeyAsync(connection, "k-1");
        if (row == "P")
        {
            return id;
        }

        await LogAsync(connection, new LogCall(1, ConfirmRegister, "k-1", TransactionSeqLogId: id, Input: "{}"));
        await LogAsync(connection, new LogCall(2, ConfirmRegister, "k-1", TransactionSeqLogId: id, Output: Output));
        if (row == "C marcada")
        {
            await SqlTestKit.ExecuteAsync(connection, $"UPDATE bks.business_log SET reversed_at = now() WHERE transaction_id = {id}");
        }

        return id;
    }

    private static Task<string> RowStateAsync(NpgsqlConnection connection, long id) => ScalarAsync<string>(connection, $"""
        SELECT status || '|' || (reversed_at IS NOT NULL)::text::char || '|' || (info_cancel IS NOT NULL)::text::char
        FROM bks.business_log WHERE transaction_id = {id}
        """);

    private static Task<string> StatusAsync(NpgsqlConnection connection, long id) =>
        ScalarAsync<string>(connection, $"SELECT status FROM bks.business_log WHERE transaction_id = {id}");

    private static Task<T> ScalarAsync<T>(NpgsqlConnection connection, string sql) => SqlTestKit.ScalarAsync<T>(connection, sql);
}
