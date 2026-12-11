using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Sample.Api.Clinic;
using Bks.Engine.Sample.Api.Gym;
using Bks.Engine.Sample.Api.Wallet;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Tests.Architecture.Sources;
using Bks.Engine.Tests.Internal.Database.PostgreSql;
using Bks.Engine.Tests.Internal.Pipeline;
using Bks.Engine.Tests.Sessions;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed class SampleApiRefusalTests(PostgreSqlFixture fixture)
{
    private static readonly DateOnly ReferenceDate = new(2026, 12, 1);

    private readonly SqlTestKit _kit = new(fixture);
    private readonly AdapterTestKit _adapter = new(fixture);

    [Theory]
    [InlineData("senha errada", 62101)]
    [InlineData("conta inexistente na senha", 62101)]
    [InlineData("conta inexistente no saldo", 62102)]
    [InlineData("dia sem treino", 62202)]
    [InlineData("aluno sem nome", 62203)]
    [InlineData("médico já cadastrado", 62301)]
    [InlineData("médico inexistente", 62302)]
    public async Task Refusal_ComesFromTheSpt_WithItsCode(string entry, int code)
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        using var engine = Engine(database);

        var error = await RefusalOfAsync(engine, entry);

        Assert.Equal((BksErrorType.Business, BksErrorOrigin.SqlBusiness, code), (error.Type, error.Origin, error.Code));
    }

    [Fact]
    public async Task UnderageStudent_IsRefusedByTheApplication_OnTheProvidedReferenceDate()
    {
        using var provider = PipelineTestKit.Build(new PortLog(), StudentRow(), configure: services =>
        {
            services.AddGym();
            services.AddSingleton<IBksReferenceDateProvider>(new FixedReferenceDate(ReferenceDate));
        });
        var birth = ReferenceDate.AddYears(-StudentExecutor.MinimumAge).AddDays(1);

        var opened = await SessionTestKit.OpenAsync(provider, new BksRequestHeader("dev-1", "gym", "u-1", null, null, null));
        Assert.True(opened.IsSuccess);
        await using var session = opened.Value!;
        var result = await session.ExecuteAsync<StudentInput, StudentCreated>(
            GymModule.StudentCreate, new StudentInput("Bia", birth), "k-89", TestContext.Current.CancellationToken);

        Assert.False(result.IsSuccess);
        Assert.Equal((BksErrorType.Business, BksErrorOrigin.Application, StudentExecutor.TooYoungCode),
            (result.Errors[0].Type, result.Errors[0].Origin, result.Errors[0].Code));
    }

    [Fact]
    public void StudentExecutor_DoesNotReadTheSystemClock()
    {
        var source = SampleSource("Gym/StudentExecutor.cs");

        Assert.DoesNotMatch(@"\bDateTime(?:Offset)?\.(?:UtcNow|Now|Today)\b|TimeProvider\.System", source);
    }

    [Fact]
    public void Program_RegistersAReferenceDateProvider()
    {
        Assert.Contains("AddBksReferenceDateProvider<", SampleSource("Program.cs"), StringComparison.Ordinal);
    }

    /// <summary>Um arquivo de texto da API de exemplo, pelo caminho sob a pasta do projeto.</summary>
    public static string SampleSource(string relative) =>
        File.ReadAllText(Path.Combine(SourceTree.FindDotnetRoot(AppContext.BaseDirectory), "samples", "Bks.Engine.Sample.Api", relative));

    private static async Task<BksError> RefusalOfAsync(ServiceProvider engine, string entry) => entry switch
    {
        "senha errada" => FirstError(await RunAsync<PasswordInput, PasswordCheck>(
            engine, WalletModule.PasswordValidate, "wallet", new PasswordInput("acc-001", "errada"), null)),
        "conta inexistente na senha" => FirstError(await RunAsync<PasswordInput, PasswordCheck>(
            engine, WalletModule.PasswordValidate, "wallet", new PasswordInput("acc-999", "senha-001"), null)),
        "conta inexistente no saldo" => FirstError(await RunAsync<BalanceInput, AccountBalance>(
            engine, WalletModule.BalanceGet, "wallet", new BalanceInput("acc-999"), null)),
        "dia sem treino" => FirstError(await RunAsync<WorkoutInput, Workout>(
            engine, GymModule.WorkoutGet, "gym", new WorkoutInput(7), null)),
        "aluno sem nome" => FirstError(await RunAsync<StudentInput, StudentCreated>(
            engine, GymModule.StudentCreate, "gym", new StudentInput("   ", new DateOnly(2000, 5, 10)), "k-89-aluno")),
        "médico já cadastrado" => FirstError(await RunAsync<DoctorInput, DoctorCreated>(
            engine, ClinicModule.DoctorCreate, "clinic", new DoctorInput("CRM-SP-100001", "Dra. Beatriz Lima"), "k-89-medico")),
        "médico inexistente" => FirstError(await RunAsync<ScheduleInput, Schedule>(
            engine, ClinicModule.ScheduleGet, "clinic", new ScheduleInput("CRM-XX-999999"), null)),
        _ => throw new ArgumentOutOfRangeException(nameof(entry), entry, null),
    };

    private static Task<BksResult<TOut>> RunAsync<TIn, TOut>(ServiceProvider engine, string code, string channel, TIn input, string? key) =>
        EndToEndTestKit.RunAsync<TIn, TOut>(engine, code, input, key, new BksRequestHeader("dev-1", channel, "u-1", "sup-1", null, null));

    private static BksError FirstError<T>(BksResult<T> result)
    {
        Assert.False(result.IsSuccess, "a transação deveria ter sido recusada");
        return result.Errors[0];
    }

    private ServiceProvider Engine(NpgsqlConnection database)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddBksEngine(new BksEngineOptions
        {
            TenantId = SampleApiSqlTests.SampleTenant,
            Secrets = new Dictionary<string, string> { ["ConnectionString"] = _adapter.EngineConnectionString(database) },
        });
        services.AddWallet().AddGym().AddClinic();
        return services.BuildServiceProvider();
    }

    private static CatalogEntry StudentRow() => new(
        GymModule.StudentCreate, 1, "gym.spt_student_create",
        """
        {
          "type": "object",
          "properties": { "name": { "type": "string" }, "birth_date": { "type": "string" } },
          "required": ["name", "birth_date"],
          "additionalProperties": false
        }
        """,
        "{}", 30, WritesLog: true, UsesIdempotency: true, RuleInSpt: false);

    private sealed class FixedReferenceDate(DateOnly date) : IBksReferenceDateProvider
    {
        public Task<BksResult<DateOnly>> GetReferenceDateAsync(BksIdentity identity, CancellationToken ct) =>
            Task.FromResult(BksResult<DateOnly>.Success(date));
    }
}
