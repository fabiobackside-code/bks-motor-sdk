using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Tests.Architecture.Sources;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

/// <summary>Cria bases limpas no contêiner e aplica nelas os scripts do motor.</summary>
internal sealed class SqlTestKit(PostgreSqlFixture fixture)
{
    private static readonly string[] InstallFolders = ["tables", "functions", "procedures", "version"];

    private const string SamplesFolder = "samples";

    /// <summary>O diretório <c>app/sql/postgresql/</c>, ao lado de <c>app/dotnet/</c>.</summary>
    public static string ScriptRoot
    {
        get
        {
            var dotnetRoot = SourceTree.FindDotnetRoot(AppContext.BaseDirectory);
            return Path.GetFullPath(Path.Combine(dotnetRoot, "..", "sql", "postgresql"));
        }
    }

    /// <summary>Uma conexão aberta, sem transação, com uma base nova e vazia.</summary>
    public async Task<NpgsqlConnection> CreateDatabaseAsync()
    {
        var name = $"t_{Guid.NewGuid():N}";
        await using (var server = new NpgsqlConnection(fixture.ServerConnectionString))
        {
            await server.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE {name}", server);
            await create.ExecuteNonQueryAsync();
        }

        var builder = new NpgsqlConnectionStringBuilder(fixture.ServerConnectionString) { Database = name, Pooling = false };
        var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    /// <summary>Uma base nova com a instalação aplicada e, a pedido, as amostras.</summary>
    public async Task<NpgsqlConnection> CreateInstalledDatabaseAsync(bool withSamples = false)
    {
        var connection = await CreateDatabaseAsync();
        await InstallAsync(connection);
        if (withSamples)
        {
            await ApplyFolderAsync(connection, SamplesFolder);
        }

        return connection;
    }

    /// <summary>Aplica <c>tables/</c>, <c>functions/</c>, <c>procedures/</c> e <c>version/</c>, nessa ordem.</summary>
    public static async Task InstallAsync(NpgsqlConnection connection)
    {
        if (!Directory.Exists(ScriptRoot))
        {
            throw new DirectoryNotFoundException($"{ScriptRoot} not found.");
        }

        foreach (var folder in InstallFolders)
        {
            await ApplyFolderAsync(connection, folder);
        }
    }

    /// <summary>Roda cada script de uma pasta pelo prefixo numérico; pasta ausente ou vazia não roda nada.</summary>
    public static async Task ApplyFolderAsync(NpgsqlConnection connection, string folder)
    {
        foreach (var script in ScriptsOf(folder))
        {
            await using var command = new NpgsqlCommand(await File.ReadAllTextAsync(script), connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    /// <summary>A pasta <c>sql/</c> da API de exemplo, sob <c>app/dotnet/samples/</c>.</summary>
    public static string SampleApiRoot =>
        Path.Combine(SourceTree.FindDotnetRoot(AppContext.BaseDirectory), "samples", "Bks.Engine.Sample.Api", "sql");

    /// <summary>Uma base nova com a instalação e o <c>sql/</c> da API de exemplo, sem as amostras do motor.</summary>
    public async Task<NpgsqlConnection> CreateSampleApiDatabaseAsync()
    {
        var connection = await CreateInstalledDatabaseAsync();
        await ApplySampleApiAsync(connection);
        return connection;
    }

    /// <summary>Roda os scripts da raiz do <c>sql/</c> da API de exemplo, pelo prefixo numérico.</summary>
    public static async Task ApplySampleApiAsync(NpgsqlConnection connection)
    {
        if (!Directory.Exists(SampleApiRoot))
        {
            throw new DirectoryNotFoundException($"{SampleApiRoot} not found.");
        }

        var scripts = Directory.EnumerateFiles(SampleApiRoot, "*.sql")
            .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal)
            .ToList();
        Assert.NotEmpty(scripts);
        foreach (var script in scripts)
        {
            await using var command = new NpgsqlCommand(await File.ReadAllTextAsync(script), connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    /// <summary>O script <c>bks_test</c> da própria suíte, copiado ao lado do assembly de teste.</summary>
    public static string TestProceduresScript => Path.Combine(AppContext.BaseDirectory, "Sql", "Scripts", "bks_test.sql");

    /// <summary>Uma base nova com a instalação, as amostras e as procedures do <c>bks_test</c>.</summary>
    public async Task<NpgsqlConnection> CreateTestProceduresDatabaseAsync()
    {
        var connection = await CreateInstalledDatabaseAsync(withSamples: true);
        await ApplyTestProceduresAsync(connection);
        return connection;
    }

    /// <summary>Aplica o <c>bks_test.sql</c> a uma base que já tem a instalação e as amostras.</summary>
    public static async Task ApplyTestProceduresAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand(await File.ReadAllTextAsync(TestProceduresScript), connection);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Roda um comando e devolve o número de linhas afetadas.</summary>
    public static async Task<int> ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteNonQueryAsync();
    }

    /// <summary>Roda uma consulta e devolve o valor único dela.</summary>
    public static async Task<T> ScalarAsync<T>(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        var value = await command.ExecuteScalarAsync();
        return (T)Convert.ChangeType(value!, typeof(T), System.Globalization.CultureInfo.InvariantCulture);
    }

    private static IEnumerable<string> ScriptsOf(string folder)
    {
        var path = Path.Combine(ScriptRoot, folder);
        if (!Directory.Exists(path))
        {
            return [];
        }

        return Directory.EnumerateFiles(path, "*.sql")
            .OrderBy(file => Path.GetFileName(file), StringComparer.Ordinal)
            .ToList();
    }
}
