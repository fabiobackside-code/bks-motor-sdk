using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Extensibility;
using Bks.Engine.Hosting;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bks.Engine.Tests.Hosting;

public sealed class AddBksTransactionTests
{
    private const string Note = "SAMPLE.NOTE";

    private static readonly BksEngineOptions Options = new()
    {
        TenantId = "acme",
        Secrets = new Dictionary<string, string> { ["ConnectionString"] = "Host=localhost;Port=1;Database=bks;Timeout=1" },
    };

    [Fact]
    public void Composition_ResolvesTheSessionFactory_WithoutOpeningAConnection()
    {
        var secrets = new CountingSecretProvider();
        var services = new ServiceCollection();
        services.AddBksEngine(Options).AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Note, Complete);
        services.AddSingleton<IBksSecretProvider>(secrets);

        using var provider = services.BuildServiceProvider();
        var factory = provider.GetRequiredService<IBksSessionFactory>();

        Assert.NotNull(factory);
        Assert.Equal(0, secrets.Calls);
    }

    private static readonly Dictionary<string, Action<IServiceCollection>> WrongRegistrations = new()
    {
        ["sem Envelope"] = services => services.AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Note, note => note.Executor<NoteExecutor>()),
        ["sem Executor"] = services => services.AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Note, note => note.Envelope(Create)),
        ["código repetido"] = services => services
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Note, Complete)
            .AddBksTransaction<NoteInput, NoteEnvelope, NoteOutput>(Note, Complete),
    };

    [Theory]
    [InlineData("sem Envelope")]
    [InlineData("sem Executor")]
    [InlineData("código repetido")]
    public void WrongRegistration_ThrowsCompositionException_WithTheCode(string registration)
    {
        var services = new ServiceCollection();
        services.AddBksEngine(Options);

        var exception = Assert.Throws<BksCompositionException>(() => WrongRegistrations[registration](services));

        Assert.Contains(Note, exception.Message, StringComparison.Ordinal);
    }

    private static void Complete(BksTransactionBuilder<NoteInput, NoteEnvelope, NoteOutput> note) =>
        note.Envelope(Create).Executor<NoteExecutor>();

    private static NoteEnvelope Create(BksEnvelopeSeed seed, NoteInput input) => new(seed, input);

    public sealed record NoteInput(string Text);

    public sealed record NoteOutput(long TransactionSeqLogId);

    public sealed class NoteEnvelope(BksEnvelopeSeed seed, NoteInput input) : BksTransactionEnvelope<NoteOutput>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { input.Text });
    }

    public sealed class NoteExecutor : BksTransactionalExecutor<NoteEnvelope, NoteOutput, NoteOutput>
    {
        protected override Task<BksResult<NoteOutput>> ApplyRuleAsync(NoteEnvelope envelope, NoteOutput validation, CancellationToken ct) =>
            Task.FromResult(BksResult<NoteOutput>.Success(validation));
    }

    private sealed class CountingSecretProvider : IBksSecretProvider
    {
        public int Calls { get; private set; }

        public Task<BksResult<BksSecret>> GetConnectionStringAsync(CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(BksResult<BksSecret>.Success(new BksSecret("Host=localhost;Port=1")));
        }

        public Task<BksResult<BksSecret>> GetSecretAsync(string name, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(BksResult<BksSecret>.Success(new BksSecret("unused")));
        }
    }
}
