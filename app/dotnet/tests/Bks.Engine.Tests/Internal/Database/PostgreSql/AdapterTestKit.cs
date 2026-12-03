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

/// <summary>O motor sobre uma base de teste: a instalação, as amostras, as procedures do <c>bks_test</c> e uma linha do catálogo.</summary>
internal sealed class AdapterTestKit(PostgreSqlFixture fixture)
{
    public const string SampleNote = "bks_sample.spt_sample_note";

    private readonly SqlTestKit _sql = new(fixture);

    /// <summary>Uma base nova com as procedures de teste; quem chama grava a linha do catálogo.</summary>
    public Task<NpgsqlConnection> CreateDatabaseAsync() => _sql.CreateTestProceduresDatabaseAsync();

    /// <summary>A string de conexão do motor com a mesma base, com o pool ligado e a ociosa fechada em segundos.</summary>
    public string EngineConnectionString(NpgsqlConnection database, string? applicationName = null) =>
        new NpgsqlConnectionStringBuilder(fixture.ServerConnectionString)
        {
            Database = database.Database,
            ApplicationName = applicationName ?? "bks-engine-tests",
            // Um pool por base de teste: a ociosa de 300 s esgota o max_connections do contêiner.
            ConnectionIdleLifetime = 5,
            ConnectionPruningInterval = 1,
        }.ConnectionString;

    /// <summary>Uma string de conexão para uma porta onde nada escuta.</summary>
    public static string ClosedPortConnectionString => "Host=127.0.0.1;Port=1;Database=bks;Username=bks;Timeout=2";

    /// <summary>O motor com a nota registrada, sem dublês: as portas são as do próprio motor.</summary>
    public static ServiceProvider EngineOver(string connectionString, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddBksEngine(SessionTestKit.Options(new() { ["ConnectionString"] = connectionString }))
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Note, note => note
                .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<NoteExecutor>());
        configure?.Invoke(services);
        return services.BuildServiceProvider();
    }

    /// <summary>Grava a linha ativa do catálogo do código, com o schema de entrada da nota e as três colunas.</summary>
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

    /// <summary>Abre uma sessão no motor e roda o código com a entrada da nota.</summary>
    public static async Task<BksResult<NoteOutput>> RunAsync(ServiceProvider engine, string key, string code = Note)
    {
        var opened = await SessionTestKit.OpenAsync(engine);
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        return await session.ExecuteAsync<NoteInput, NoteOutput>(code, Hello, key, TestContext.Current.CancellationToken);
    }

    /// <summary>Abre uma sessão e devolve a visão interna dela, para os testes que chamam uma porta direto.</summary>
    public static async Task<BksSession> OpenAsync(ServiceProvider engine)
    {
        var opened = await SessionTestKit.OpenAsync(engine);
        Assert.True(opened.IsSuccess);
        return Assert.IsType<BksSession>(opened.Value);
    }

    /// <summary>As linhas da nota e do log, para provar que a chamada recusada não gravou nada.</summary>
    public static Task<long> WrittenRowsAsync(NpgsqlConnection database) =>
        SqlTestKit.ScalarAsync<long>(database, "SELECT (SELECT count(*) FROM bks_sample.note) + (SELECT count(*) FROM bks.business_log)");

    /// <summary>O estado da chave em <c>bks.idempotency</c>.</summary>
    public static Task<int> KeyStatusAsync(NpgsqlConnection database, string key) =>
        SqlTestKit.ScalarAsync<int>(database, $"SELECT status FROM bks.idempotency WHERE idempotency_key = '{key}'");

    private static string Bool(bool value) => value ? "true" : "false";
}

/// <summary>Registra os comandos que o Npgsql roda enquanto está vivo; abrir a conexão física não é comando.</summary>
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

/// <summary>Registra o envelope e o executor da nota sob outro código, para as procedures de teste.</summary>
internal static class NoteRegistration
{
    public static IServiceCollection AddBksTransactionOf(this IServiceCollection services, string code) =>
        services.AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(code, note => note
            .Envelope((seed, input) => new NoteEnvelope(seed, input)).Executor<NoteExecutor>());
}
