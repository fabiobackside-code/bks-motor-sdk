using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Internal.Database.PostgreSql;
using Bks.Engine.Tests.Internal.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class SampleApiSqlTests(PostgreSqlFixture fixture)
{
    public const string SampleTenant = "demo";
    public const string PasswordCode = "WALLET.PASSWORD.VALIDATE";
    public const string Account = "acc-001";
    public const string ValidPassword = "senha-001";
    public const string WrongPassword = "errada-999";

    private static readonly string[] Catalog =
    [
        "CLINIC.DOCTOR.CREATE,true,true,true",
        "CLINIC.SCHEDULE.GET,false,false,false",
        "GYM.STUDENT.CREATE,true,true,false",
        "GYM.WORKOUT.GET,false,false,false",
        "WALLET.BALANCE.GET,false,false,false",
        "WALLET.PASSWORD.VALIDATE,false,false,false",
        "WALLET.PAYMENT,true,true,false",
        "WALLET.PAYMENT.RECEIPT,true,true,false",
        "WALLET.PAYMENT.REVERSAL,true,true,false",
    ];

    private readonly SqlTestKit _kit = new(fixture);
    private readonly AdapterTestKit _adapter = new(fixture);

    [Fact]
    public async Task Scripts_ApplyInOrder_AndTheCatalogHasTheNineRowsOfTheTable()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();

        var rows = await RowsAsync(database, """
            SELECT transaction_code || ',' || writes_log::text || ',' || uses_idempotency::text || ',' || rule_in_spt::text
              FROM bks.transaction_catalog WHERE active ORDER BY transaction_code
            """);

        Assert.Equal(Catalog, rows);
    }

    [Fact]
    public async Task PasswordRow_HasNoLogAndNoKey()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();

        var row = await SqlTestKit.ScalarAsync<string>(database, $"""
            SELECT writes_log::text || ',' || uses_idempotency::text
              FROM bks.transaction_catalog WHERE transaction_code = '{PasswordCode}' AND active
            """);

        Assert.Equal("false,false", row);
    }

    [Fact]
    public async Task PasswordValidation_KeepsThePasswordOutOfEverySpan()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        using var engine = Engine(database);
        using var spans = new ConcurrentSpans();

        var valid = await EndToEndTestKit.RunAsync<PasswordInput, PasswordCheck>(
            engine, PasswordCode, new PasswordInput(Account, ValidPassword), null);
        await EndToEndTestKit.RunAsync<PasswordInput, PasswordCheck>(engine, PasswordCode, new PasswordInput(Account, WrongPassword), null);

        Assert.True(valid.IsSuccess, EndToEndTestKit.Errors(valid));
        Assert.Equal(2, spans.Stopped.Count(span => span.OperationName == BksDiagnostics.TransactionExecuteSpanName
            && Equals(span.GetTagItem(BksDiagnostics.TransactionCodeTag), PasswordCode)));
        Assert.Contains(spans.Stopped, span => span.OperationName.StartsWith(BksDiagnostics.SptSpanPrefix, StringComparison.Ordinal));
        var leaks = spans.Stopped.SelectMany(TextsOf)
            .Where(text => text.Contains(ValidPassword, StringComparison.Ordinal) || text.Contains(WrongPassword, StringComparison.Ordinal))
            .ToList();
        Assert.True(leaks.Count == 0, string.Join("; ", leaks));
        Assert.Equal(0L, await EndToEndTestKit.CountAsync(database, "bks.business_log", $"transaction_code = '{PasswordCode}'"));
        Assert.Equal(0L, await EndToEndTestKit.CountAsync(database, "bks.idempotency"));
    }

    private ServiceProvider Engine(NpgsqlConnection database)
    {
        var services = new ServiceCollection();
        services.AddBksEngine(new BksEngineOptions
        {
            TenantId = SampleTenant,
            Secrets = new Dictionary<string, string> { ["ConnectionString"] = _adapter.EngineConnectionString(database) },
        })
            .AddBksTransaction<PasswordInput, PasswordEnvelope, PasswordCheck>(PasswordCode, password => password
                .Envelope((seed, input) => new PasswordEnvelope(seed, input)).Executor<PasswordExecutor>());
        return services.BuildServiceProvider();
    }

    private static IEnumerable<string> TextsOf(Activity span) =>
        new[] { span.DisplayName, span.StatusDescription ?? string.Empty }
            .Concat(span.TagObjects.Select(tag => $"{tag.Key}={tag.Value}"))
            .Concat(span.Events.SelectMany(item => item.Tags.Select(tag => $"{item.Name}:{tag.Key}={tag.Value}")));

    private static async Task<List<string>> RowsAsync(NpgsqlConnection database, string sql)
    {
        await using var command = new NpgsqlCommand(sql, database);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
        {
            rows.Add(reader.GetString(0));
        }

        return rows;
    }

    public sealed class PasswordInput(string accountId, string password)
    {
        public string AccountId { get; } = accountId;

        public string Password { get; } = password;
    }

    public sealed record PasswordCheck([property: JsonPropertyName("valid")] bool Valid);

    public sealed class PasswordEnvelope(BksEnvelopeSeed seed, PasswordInput input) : BksTransactionEnvelope<PasswordCheck>(seed)
    {
        public override BksActionMessage ToInputMessage() =>
            BksActionMessage.From(new { account_id = input.AccountId, password = input.Password });
    }

    public sealed class PasswordExecutor : BksTransactionalExecutor<PasswordEnvelope, PasswordCheck, PasswordCheck>
    {
        protected override Task<BksResult<PasswordCheck>> ApplyRuleAsync(
            PasswordEnvelope envelope, PasswordCheck validation, CancellationToken ct) =>
            Task.FromResult(BksResult<PasswordCheck>.Success(validation));
    }

    /// <summary>Todo span da fonte do motor, guardado por um listener que tolera as suítes em paralelo.</summary>
    internal sealed class ConcurrentSpans : IDisposable
    {
        private readonly ConcurrentQueue<Activity> _stopped = new();
        private readonly ActivityListener _listener;

        public ConcurrentSpans()
        {
            _listener = new ActivityListener
            {
                ShouldListenTo = source => source.Name == BksDiagnostics.SourceName,
                Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
                ActivityStopped = _stopped.Enqueue,
            };
            ActivitySource.AddActivityListener(_listener);
        }

        public IReadOnlyList<Activity> Stopped => [.. _stopped];

        public void Dispose() => _listener.Dispose();
    }
}
