using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Database.PostgreSql;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Internal.Database.PostgreSql;
using Bks.Engine.Tests.Internal.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class SampleDoctorRaceTests(PostgreSqlFixture fixture)
{
    public const string SampleTenant = SampleApiSqlTests.SampleTenant;
    public const string DoctorCode = "CLINIC.DOCTOR.CREATE";
    public const int DoctorAlreadyRegistered = 62301;

    private const string Registry = "CRM-SP-123456";
    private const int ValidateBit = 1;
    private const int ExecuteBit = 2;
    private const int CancelBit = 8;

    private readonly SqlTestKit _kit = new(fixture);
    private readonly AdapterTestKit _adapter = new(fixture);

    [Fact]
    public async Task TwoSessions_HeldAfterValidate_OneCreates_TheOtherIsRefusedByTheExecute()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        var gate = new ValidateGate(2);
        using var engine = Engine(database, gate);

        var results = await Task.WhenAll(CreateAsync(engine, "k-66-a"), CreateAsync(engine, "k-66-b"));

        var created = Assert.Single(results, result => result.Result.IsSuccess);
        var refused = Assert.Single(results, result => !result.Result.IsSuccess);
        var error = Assert.Single(refused.Result.Errors);
        Assert.Equal((BksErrorType.Business, DoctorAlreadyRegistered), (error.Type, error.Code));
        Assert.Contains(gate.Calls, call => call.Key == refused.Key && (call.Action & ExecuteBit) != 0);
        Assert.DoesNotContain(gate.Calls, call => call.Key == refused.Key && (call.Action & CancelBit) != 0);
        Assert.Equal(0L, await EndToEndTestKit.CountAsync(database, "bks.business_log", $"idempotency_key = '{refused.Key}'"));
        Assert.Equal($"3,{DoctorAlreadyRegistered}", await EndToEndTestKit.KeyStateAsync(database, refused.Key));
        Assert.Equal("2,", await EndToEndTestKit.KeyStateAsync(database, created.Key));
        Assert.Equal(1L, await EndToEndTestKit.CountAsync(database, "clinic.doctor", $"registry = '{Registry}'"));
    }

    private static async Task<(string Key, BksResult<DoctorCreated> Result)> CreateAsync(ServiceProvider engine, string key) =>
        (key, await EndToEndTestKit.RunAsync<DoctorInput, DoctorCreated>(engine, DoctorCode, new DoctorInput(Registry, "Dra. Ana"), key));

    private ServiceProvider Engine(NpgsqlConnection database, ValidateGate gate)
    {
        var services = new ServiceCollection();
        services.AddBksEngine(new BksEngineOptions
        {
            TenantId = SampleTenant,
            Secrets = new Dictionary<string, string> { ["ConnectionString"] = _adapter.EngineConnectionString(database) },
        })
            .AddBksTransaction<DoctorInput, DoctorEnvelope, DoctorCreated>(DoctorCode, doctor => doctor
                .Envelope((seed, input) => new DoctorEnvelope(seed, input)).Executor<DoctorExecutor>());
        services.AddScoped<PostgreSqlSptRunner>();
        services.AddScoped<ISptRunner>(provider => new HoldingRunner(provider.GetRequiredService<PostgreSqlSptRunner>(), gate));
        return services.BuildServiceProvider();
    }

    public sealed record DoctorInput(string Registry, string Name);

    public sealed record DoctorCreated([property: JsonPropertyName("transaction_id")] long? TransactionSeqLogId);

    public sealed class DoctorEnvelope(BksEnvelopeSeed seed, DoctorInput input) : BksTransactionEnvelope<DoctorCreated>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { registry = input.Registry, name = input.Name });
    }

    public sealed class DoctorExecutor : BksTransactionalExecutor<DoctorEnvelope, DoctorCreated, DoctorCreated>
    {
        protected override Task<BksResult<DoctorCreated>> ApplyRuleAsync(
            DoctorEnvelope envelope, DoctorCreated validation, CancellationToken ct) =>
            Task.FromResult(BksResult<DoctorCreated>.Success(validation));
    }

    /// <summary>Grava toda chamada e segura cada Validate até todas as sessões terem validado.</summary>
    private sealed class ValidateGate(int sessions)
    {
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _arrived;

        public ConcurrentQueue<(string? Key, int Action)> Calls { get; } = new();

        public async Task PassAsync(SptCall call)
        {
            Calls.Enqueue((call.Context.IdempotencyKey, call.Action));
            if ((call.Action & ValidateBit) == 0 || (call.Action & ExecuteBit) != 0)
            {
                return;
            }

            if (Interlocked.Increment(ref _arrived) == sessions)
            {
                _released.TrySetResult();
            }

            await _released.Task.WaitAsync(TimeSpan.FromSeconds(30));
        }
    }

    private sealed class HoldingRunner(ISptRunner inner, ValidateGate gate) : ISptRunner
    {
        public async Task<BksResult<SptOutcome>> RunAsync(SptCall call, CancellationToken ct)
        {
            var outcome = await inner.RunAsync(call, ct);
            await gate.PassAsync(call);
            return outcome;
        }
    }
}
