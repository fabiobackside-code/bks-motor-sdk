using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Bks.Engine.Sample.Api.Clinic;
using Bks.Engine.Sample.Api.Gym;
using Bks.Engine.Sample.Api.Wallet;
using Bks.Engine.Tests.Architecture.Sources;
using Npgsql;
using NJsonSchema;
using Xunit;

namespace Bks.Engine.Tests.Sql;

[Collection(PostgreSqlCollection.Name)]
public sealed partial class SampleApiShapeTests(PostgreSqlFixture fixture)
{
    private readonly SqlTestKit _kit = new(fixture);

    [Fact]
    public void PasswordInput_IsASealedClass_AndItsTextHasNoPassword()
    {
        var input = new PasswordInput("acc-001", "s3nh@-90");

        Assert.DoesNotContain("s3nh@-90", input.ToString(), StringComparison.Ordinal);
        Assert.True(typeof(PasswordInput).IsSealed);
        Assert.DoesNotContain(typeof(PasswordInput).GetMethods(), method => method.Name == "<Clone>$");
    }

    [Fact]
    public async Task PasswordValidation_RunsCrypt_OnBothPaths_AndRefusesBothWithTheSameText()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();

        var body = await SqlTestKit.ScalarAsync<string>(database, """
            SELECT p.prosrc FROM pg_proc AS p JOIN pg_namespace AS n ON n.oid = p.pronamespace
            WHERE n.nspname = 'wallet' AND p.proname = 'spt_password_validate'
            """);

        Assert.Matches(@"crypt\(\s*\w+\s*,\s*'\$2[aby]\$", body);
        Assert.Matches(@"crypt\(\s*\w+\s*,\s*\w+\.password_hash\s*\)", body);
        var messages = Refusal62101().Matches(body).Select(match => match.Groups["message"].Value).Distinct().ToList();
        Assert.Single(messages);
    }

    [Fact]
    public async Task Confirmed_HasNoDefault_InTheStudentAndTheDoctor()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();

        var defaults = await SqlTestKit.ScalarAsync<long>(database, """
            SELECT count(*) FROM information_schema.columns
            WHERE column_name = 'confirmed' AND table_schema IN ('gym', 'clinic') AND column_default IS NOT NULL
            """);

        Assert.Equal(0L, defaults);
    }

    [Theory]
    [InlineData("INSERT INTO gym.student (tenant_id, transaction_id, name, birth_date) VALUES ('demo', 1, 'Ana', date '2000-01-01')")]
    [InlineData("INSERT INTO clinic.doctor (tenant_id, registry, name, transaction_id) VALUES ('demo', 'CRM-T-1', 'Dra. T', 1)")]
    public async Task InsertWithoutConfirmed_IsRefused_WithNotNull(string insert)
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();

        var refused = await Assert.ThrowsAsync<PostgresException>(() => SqlTestKit.ExecuteAsync(database, insert));

        Assert.Equal(PostgresErrorCodes.NotNullViolation, refused.SqlState);
    }

    [Fact]
    public async Task DoctorWithoutTransaction_AndNotConfirmed_IsRefused_ByTheCheck()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();

        var refused = await Assert.ThrowsAsync<PostgresException>(() => SqlTestKit.ExecuteAsync(database,
            "INSERT INTO clinic.doctor (tenant_id, registry, name, transaction_id, confirmed) VALUES ('demo', 'CRM-T-2', 'Dr. T', NULL, false)"));

        Assert.Equal(PostgresErrorCodes.CheckViolation, refused.SqlState);
    }

    [Theory]
    [InlineData(typeof(StudentExecutor))]
    [InlineData(typeof(DoctorExecutor))]
    public void WritingTransactions_HaveTheirOwnValidationType(Type executor)
    {
        var arguments = executor.BaseType!.GetGenericArguments();

        Assert.NotEqual(arguments[2], arguments[1]);
    }

    [Fact]
    public void KeyOf_UsesTheOptionalHeaderRule_InOnePlace()
    {
        var endpoints = SampleApiRefusalTests.SampleSource("Transactions/TransactionEndpoints.cs");
        var keyOf = endpoints[endpoints.IndexOf("KeyOf(HttpRequest", StringComparison.Ordinal)..];

        Assert.Contains("RequestHeaders.Optional(", keyOf, StringComparison.Ordinal);
        Assert.DoesNotContain(".Length == 0", keyOf, StringComparison.Ordinal);
    }

    [Fact]
    public void SampleExecutors_DoNotCreateErrors_WithTheEngineOrigin()
    {
        var root = Path.Combine(SourceTree.FindDotnetRoot(AppContext.BaseDirectory), "samples", "Bks.Engine.Sample.Api");
        var offenders = Directory.EnumerateFiles(root, "*Executor.cs", SearchOption.AllDirectories)
            .Where(path => File.ReadAllText(path).Contains("BksErrorOrigin.Engine", StringComparison.Ordinal))
            .Select(path => Path.GetFileName(path))
            .ToList();

        Assert.Empty(offenders);
    }

    [Fact]
    public async Task HttpBodies_PassTheInputSchema_OfTheCodeTheRouteCalls()
    {
        await using var database = await _kit.CreateSampleApiDatabaseAsync();
        var routes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["/wallet/password/validate"] = WalletModule.PasswordValidate,
            ["/wallet/balance"] = WalletModule.BalanceGet,
            ["/wallet/payments"] = WalletModule.Payment,
            ["/wallet/payments/evaluate"] = WalletModule.Payment,
            ["/wallet/receipt-payments"] = WalletModule.ReceiptPayment,
            ["/wallet/payments/{{pagamentoEstornado.response.body.$.transaction_id}}/reverse"] = WalletModule.PaymentReversal,
            ["/gym/students"] = GymModule.StudentCreate,
            ["/gym/workout"] = GymModule.WorkoutGet,
            ["/clinic/doctors"] = ClinicModule.DoctorCreate,
            ["/clinic/schedule"] = ClinicModule.ScheduleGet,
        };

        var calls = HttpCall().Matches(SampleApiRefusalTests.SampleSource("Bks.Engine.Sample.Api.http")).ToList();
        Assert.NotEmpty(calls);
        var violations = new List<string>();
        foreach (var call in calls)
        {
            var route = call.Groups["route"].Value;
            Assert.True(routes.ContainsKey(route), $"rota sem código: {route}");
            var text = await SqlTestKit.ScalarAsync<string>(database,
                $"SELECT input_schema::text FROM bks.transaction_catalog WHERE transaction_code = '{routes[route]}' AND active");
            var schema = await JsonSchema.FromJsonAsync(text, TestContext.Current.CancellationToken);
            violations.AddRange(schema.Validate(call.Groups["body"].Value).Select(error => $"{route}: {error.Path} {error.Kind}"));
        }

        Assert.Empty(violations);
    }

    [GeneratedRegex(@"'code',\s*62101,\s*'message',\s*'(?<message>[^']*)'")]
    private static partial Regex Refusal62101();

    [GeneratedRegex(@"^POST \{\{api\}\}(?<route>\S+)\r?\n(?:[^\r\n]+\r?\n)*\r?\n(?<body>\{[^\r\n]*\})", RegexOptions.Multiline)]
    private static partial Regex HttpCall();
}
