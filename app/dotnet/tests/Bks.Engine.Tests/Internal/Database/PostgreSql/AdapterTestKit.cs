using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Session;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Internal.Pipeline;
using Bks.Engine.Tests.Sessions;
using Bks.Engine.Tests.Sql;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Internal.Database.PostgreSql;

/// <summary>The engine over a test database: the installation, the samples, the <c>bks_test</c> procedures and a catalog row.</summary>
internal sealed class AdapterTestKit(PostgreSqlFixture fixture)
{
    public const string SampleNote = "bks_sample.spt_sample_note";

    private readonly SqlTestKit _sql = new(fixture);

    /// <summary>A new database with the test procedures; the caller writes the catalog row.</summary>
    public Task<NpgsqlConnection> CreateDatabaseAsync() => _sql.CreateTestProceduresDatabaseAsync();

    /// <summary>The engine's connection string to the same database, with pooling on.</summary>
    public string EngineConnectionString(NpgsqlConnection database, string? applicationName = null) =>
        new NpgsqlConnectionStringBuilder(fixture.ServerConnectionString)
        {
            Database = database.Database,
            ApplicationName = applicationName ?? "bks-engine-tests",
        }.ConnectionString;

    /// <summary>A connection string to a port where nothing listens.</summary>
    public static string ClosedPortConnectionString => "Host=127.0.0.1;Port=1;Database=bks;Username=bks;Timeout=2";

    /// <summary>The engine with the note registered, without doubles: the ports are the engine's own.</summary>
    public static ServiceProvider EngineOver(string connectionString, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddBksEngine(SessionTestKit.Options(new() { ["ConnectionString"] = connectionString }))
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Note, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<NoteExecutor>());
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }

    /// <summary>Writes the active catalog row of the code, with the note's input schema and the three columns.</summary>
    public static Task WriteCatalogAsync(
        NpgsqlConnection database,
        string code = Note,
        string sptName = SampleNote,
        int timeoutSeconds = 30,
        bool active = true,
        bool writesLog = true,
        bool usesIdempotency = true,
        bool ruleInSpt = false) =>
        SqlTestKit.ExecuteAsync(database, $"""
            INSERT INTO bks.transaction_catalog
                (transaction_code, version, spt_name, input_schema, output_schema, active, timeout_seconds,
                 writes_log, uses_idempotency, rule_in_spt)
            VALUES
                ('{code}', 1, '{sptName.Replace("'", "''", StringComparison.Ordinal)}', '{NoteInputSchema}'::jsonb, '{"{}"}'::jsonb,
                 {Bool(active)}, {timeoutSeconds}, {Bool(writesLog)}, {Bool(usesIdempotency)}, {Bool(ruleInSpt)})
            """);

    /// <summary>Opens a session on the engine and runs the code with the note's input.</summary>
    public static async Task<BksResult<NoteOutput>> RunAsync(ServiceProvider engine, string key, string code = Note)
    {
        var opened = await SessionTestKit.OpenAsync(engine);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        return await session.ExecuteAsync<NoteInput, NoteOutput>(code, Hello, key, TestContext.Current.CancellationToken);
    }

    /// <summary>Opens a session and hands back its internal view, for the tests that call a port directly.</summary>
    public static async Task<BksSession> OpenAsync(ServiceProvider engine)
    {
        var opened = await SessionTestKit.OpenAsync(engine);
        Assert.True(opened.IsSuccess);
        return Assert.IsType<BksSession>(opened.Value);
    }

    /// <summary>The rows of the note and of the log, to prove a refused call wrote nothing.</summary>
    public static Task<long> WrittenRowsAsync(NpgsqlConnection database) =>
        SqlTestKit.ScalarAsync<long>(database, "SELECT (SELECT count(*) FROM bks_sample.note) + (SELECT count(*) FROM bks.business_log)");

    /// <summary>The state of the key in <c>bks.idempotency</c>.</summary>
    public static Task<int> KeyStatusAsync(NpgsqlConnection database, string key) =>
        SqlTestKit.ScalarAsync<int>(database, $"SELECT status FROM bks.idempotency WHERE idempotency_key = '{key}'");

    private static string Bool(bool value) => value ? "true" : "false";
}

/// <summary>Records the commands Npgsql runs while it is alive; the physical connection open is not a command.</summary>
internal sealed class CommandCounter : IDisposable
{
    private readonly ActivityListener _listener;
    private readonly List<string> _commands = [];

    public CommandCounter()
    {
        _listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == "Npgsql",
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (activity.DisplayName.StartsWith("CONNECT", StringComparison.Ordinal))
                {
                    return;
                }

                lock (_commands)
                {
                    _commands.Add(activity.DisplayName);
                }
            },
        };
        ActivitySource.AddActivityListener(_listener);
    }

    public IReadOnlyList<string> Commands
    {
        get
        {
            lock (_commands)
            {
                return [.. _commands];
            }
        }
    }

    public void Dispose() => _listener.Dispose();
}

/// <summary>Registers the note's envelope and executor under another code, for the test procedures.</summary>
internal static class NoteRegistration
{
    public static IServiceCollection AddBksTransactionOf(this IServiceCollection services, string code) =>
        services.AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(code, note => note
            .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<NoteExecutor>());
}
