using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Tests.Architecture.Sources;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

/// <summary>Creates clean databases in the container and applies the engine scripts to them.</summary>
internal sealed class SqlTestKit(PostgreSqlFixture fixture)
{
    private static readonly string[] InstallFolders = ["tables", "functions", "procedures", "version"];

    private const string SamplesFolder = "samples";

    /// <summary>The <c>app/sql/postgresql/</c> directory, next to <c>app/dotnet/</c>.</summary>
    public static string ScriptRoot
    {
        get
        {
            var dotnetRoot = SourceTree.FindDotnetRoot(AppContext.BaseDirectory);
            return Path.GetFullPath(Path.Combine(dotnetRoot, "..", "sql", "postgresql"));
        }
    }

    /// <summary>An open connection, without transaction, to a new empty database.</summary>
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

    /// <summary>A new database with the installation applied and, on request, the samples.</summary>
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

    /// <summary>Applies <c>tables/</c>, <c>functions/</c>, <c>procedures/</c> and <c>version/</c>, in order.</summary>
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

    /// <summary>Runs every script of one folder by its numeric prefix; a missing or empty folder runs nothing.</summary>
    public static async Task ApplyFolderAsync(NpgsqlConnection connection, string folder)
    {
        foreach (var script in ScriptsOf(folder))
        {
            await using var command = new NpgsqlCommand(await File.ReadAllTextAsync(script), connection);
            await command.ExecuteNonQueryAsync();
        }
    }

    /// <summary>The <c>sql/</c> folder of the sample API, under <c>app/dotnet/samples/</c>.</summary>
    public static string SampleApiRoot =>
        Path.Combine(SourceTree.FindDotnetRoot(AppContext.BaseDirectory), "samples", "Bks.Engine.Sample.Api", "sql");

    /// <summary>A new database with the installation and the sample API's <c>sql/</c>, without the engine samples.</summary>
    public async Task<NpgsqlConnection> CreateSampleApiDatabaseAsync()
    {
        var connection = await CreateInstalledDatabaseAsync();
        await ApplySampleApiAsync(connection);
        return connection;
    }

    /// <summary>Runs the scripts at the top of the sample API's <c>sql/</c>, by their numeric prefix.</summary>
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

    /// <summary>The suite's own <c>bks_test</c> script, copied next to the test assembly.</summary>
    public static string TestProceduresScript => Path.Combine(AppContext.BaseDirectory, "Sql", "Scripts", "bks_test.sql");

    /// <summary>A new database with the installation, the samples and the <c>bks_test</c> procedures.</summary>
    public async Task<NpgsqlConnection> CreateTestProceduresDatabaseAsync()
    {
        var connection = await CreateInstalledDatabaseAsync(withSamples: true);
        await ApplyTestProceduresAsync(connection);
        return connection;
    }

    /// <summary>Applies <c>bks_test.sql</c> to a database that already has the installation and the samples.</summary>
    public static async Task ApplyTestProceduresAsync(NpgsqlConnection connection)
    {
        await using var command = new NpgsqlCommand(await File.ReadAllTextAsync(TestProceduresScript), connection);
        await command.ExecuteNonQueryAsync();
    }

    /// <summary>Runs one statement and returns the number of affected rows.</summary>
    public static async Task<int> ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return await command.ExecuteNonQueryAsync();
    }

    /// <summary>Runs one query and returns its single value.</summary>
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
