using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

[assembly: AssemblyFixture(typeof(Bks.Engine.Tests.EngineFixture))]

namespace Bks.Engine.Tests;

/// <summary>Um banco novo por execução. Usa BKSENGINETESTDB se existir; senão, sobe um contêiner.</summary>
public sealed class EngineFixture : IAsyncLifetime
{
    private PostgreSqlContainer? container;
    private int sequence;

    public string ConnectionString { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable("BKSENGINETESTDB");
        if (string.IsNullOrEmpty(server))
        {
            container = new PostgreSqlBuilder("postgres:18-alpine").Build();
            await container.StartAsync();
            server = container.GetConnectionString();
        }

        var database = $"bksengine{Guid.NewGuid():N}";
        await using (var admin = new NpgsqlConnection(server))
        {
            await admin.ExecuteAsync($"CREATE DATABASE {database}");
        }

        ConnectionString = new NpgsqlConnectionStringBuilder(server) { Database = database, MaxPoolSize = 60 }.ConnectionString;
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Sql"), "*.sql", SearchOption.AllDirectories)
            .OrderBy(static file => !file.Contains("Engine", StringComparison.Ordinal) || Path.GetFileName(file) == "wallet.sql")
            .ThenBy(Path.GetFileName, StringComparer.Ordinal))
        {
            await RunAsync(await File.ReadAllTextAsync(file));
        }
    }

    public async Task RunAsync(string sql, object? values = null)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        await connection.ExecuteAsync(sql, values);
    }

    public async Task<T?> ReadAsync<T>(string sql, object? values = null)
    {
        await using var connection = new NpgsqlConnection(ConnectionString);
        return await connection.ExecuteScalarAsync<T>(sql, values);
    }

    /// <summary>Um tenant e um código de depósito só deste teste.</summary>
    /// <summary>Com <paramref name="withSensitiveKey"/> falso, o tenant não tem chave de HMAC.</summary>
    public async Task<Scenario> NewScenarioAsync(Action<BksEngineBuilder, int>? extra = null, bool withSensitiveKey = true)
    {
        var number = Interlocked.Increment(ref sequence);
        var tenant = withSensitiveKey ? $"tenant{number}" : $"tenant{number}{TestTenants.NoKeySuffix}";
        var scenario = new Scenario(this, tenant, number * 100, extra);
        await RunAsync("INSERT INTO wallet.account VALUES (@Tenant, '001', 100)", new { scenario.Tenant });
        await scenario.RegisterAsync(1, "wallet.sptDeposit");
        return scenario;
    }

    public async ValueTask DisposeAsync()
    {
        NpgsqlConnection.ClearAllPools();
        if (container is not null)
        {
            await container.DisposeAsync();
        }
    }
}

public sealed class Scenario(EngineFixture fixture, string tenant, int code, Action<BksEngineBuilder, int>? extra) : IAsyncDisposable
{
    public const string Tag = "WALLET.DEPOSIT";

    /// <summary>Somados ao código do cenário, dão os códigos das outras linhas que o teste registra.</summary>
    public const int Echo = 1, Pay = 2, Reverse = 3, Read = 4, Write = 5;

    public const string InputLayout = "account text(20), amount decimal, pin text(6) optional sensitive";

    private readonly ServiceProvider services = new ServiceCollection()
        .AddSingleton(new TestDatabase(fixture.ConnectionString))
        .AddSingleton<StepProbe>()
        .AddBksEngine(engine =>
        {
            engine.UsePostgreSql().Tenants<TestTenants>().Identity<TestIdentity>().Authorization<TestAuthorizer>();
            extra?.Invoke(engine, code);
        })
        .BuildServiceProvider(validateScopes: true);

    public string Tenant { get; } = tenant;

    public int Code { get; } = code;

    public IBksEngine Engine => services.GetRequiredService<IBksEngine>();

    public StepProbe Probe => services.GetRequiredService<StepProbe>();

    /// <summary>A versão 2, com etapa em código, já corrente.</summary>
    public async Task UseCodeAsync(string? procedure = "wallet.sptDeposit", string contract = "BKS", bool requiresCode = true, string input = InputLayout)
    {
        await fixture.RunAsync(
            "CALL bks.spxCatalogRegister(@Code, @Tag, 2, 'SinglePhase', @procedure, bks.fcnLayout(@input), bks.fcnLayout('balance decimal'), @contract, @requiresCode)",
            new { Code, Tag, procedure, contract, requiresCode, input });
        await fixture.RunAsync("CALL bks.spxCatalogActivate(@Code, 2)", new { Code });
    }

    public Task RegisterAsync(int version, string procedure, string mode = "SinglePhase", int timeoutSeconds = 30, string input = InputLayout) => fixture.RunAsync(
        "CALL bks.spxCatalogRegister(@Code, @Tag, @version, @mode, @procedure, bks.fcnLayout(@input), bks.fcnLayout('balance decimal'), pTimeoutSeconds => @timeoutSeconds)",
        new { Code, Tag, version, mode, procedure, input, timeoutSeconds });

    public Task<IBksSession> OpenAsync(string user = "ana") => OpenAsync(new BksSessionRequest { TenantId = Tenant, UserId = user, Channel = "app" });

    public async Task<IBksSession> OpenAsync(BksSessionRequest request) =>
        (await Engine.OpenSessionAsync(request, TestContext.Current.CancellationToken)).Value!;

    public async Task<BksResult<BksReply>> DepositAsync(string amount, string key, string user = "ana", string? json = null)
    {
        await using var session = await OpenAsync(user);
        return await session.ExecuteAsync(
            Code, BksPayload.Parse(json ?? $$"""{"account":"001","amount":{{amount}}}"""), key, TestContext.Current.CancellationToken);
    }

    public Task<decimal> BalanceAsync() => fixture.ReadAsync<decimal>("SELECT balance FROM wallet.account WHERE tenantId = @Tenant", new { Tenant });

    public Task<int> LogCountAsync() => fixture.ReadAsync<int>("SELECT count(*) FROM bks.transactionLog WHERE tenantId = @Tenant", new { Tenant });

    public ValueTask DisposeAsync() => services.DisposeAsync();
}

/// <summary>Conta o que as etapas dos testes fizeram e guarda o contexto que cada uma recebeu.</summary>
public sealed class StepProbe
{
    private readonly System.Collections.Concurrent.ConcurrentQueue<BksTransactionContext> seen = new();
    private int calls;

    public int Calls => calls;

    public BksTransactionContext[] Seen => [.. seen];

    public void Hit(BksTransactionContext? context = null)
    {
        Interlocked.Increment(ref calls);
        if (context is not null)
        {
            seen.Enqueue(context);
        }
    }
}

public sealed record TestDatabase(string ConnectionString);

public sealed class TestTenants(TestDatabase database) : IBksTenantDirectory
{
    public const string NoKeySuffix = "nokey";

    public Task<BksResult<BksTenant>> ResolveAsync(string tenantId, CancellationToken ct) => Task.FromResult(
        BksResult<BksTenant>.Success(new()
        {
            TenantId = tenantId,
            ConnectionString = new BksSecret(database.ConnectionString),
            SensitiveKey = tenantId.EndsWith(NoKeySuffix, StringComparison.Ordinal) ? null : new BksSecret($"hmac-{tenantId}"),
        }));
}

public sealed class TestIdentity : IBksIdentityResolver
{
    public Task<BksResult<BksIdentity>> ResolveAsync(BksSessionRequest request, CancellationToken ct) => Task.FromResult(
        BksResult<BksIdentity>.Success(new() { TenantId = request.UserId == "intruso" ? "outro" : request.TenantId, UserId = request.UserId }));
}

public sealed class TestAuthorizer : IBksAuthorizer
{
    public Task<BksResult<bool>> AuthorizeAsync(BksIdentity identity, int transactionCode, CancellationToken ct) =>
        Task.FromResult(BksResult<bool>.Success(identity.UserId != "semacesso"));
}
