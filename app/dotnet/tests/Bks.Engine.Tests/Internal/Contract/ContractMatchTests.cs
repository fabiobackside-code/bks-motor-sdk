using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Tests.Internal.Pipeline;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static Bks.Engine.Tests.Internal.Pipeline.PipelineTestKit;

namespace Bks.Engine.Tests.Internal.Contract;

public sealed class ContractMatchTests
{
    private const string TextSchema = """
        {
          "$schema": "http://json-schema.org/draft-07/schema#",
          "type": "object",
          "properties": { "text": { "type": "string" } },
          "required": ["text"],
          "additionalProperties": false
        }
        """;

    private const string WithExtra = "BODY.EXTRA";
    private const string WithoutText = "BODY.COUNT";
    private const string RenamedText = "BODY.RENAMED";

    [Theory]
    [InlineData(WithExtra)]
    [InlineData(WithoutText)]
    public async Task BodyThatDoesNotMatchTheSchema_Returns40004(string code)
    {
        using var provider = BuildWithBodies(new PortLog());

        var result = await ExecuteAsync<NoteOutput>(provider, "k-1", code);

        AssertFailure(result, BksErrorType.Contract, 40004);
    }

    [Fact]
    public async Task BodyWithTheSerializedName_PassesTheMatch()
    {
        using var provider = BuildWithBodies(new PortLog());

        var result = await ExecuteAsync<NoteOutput>(provider, "k-1", RenamedText);

        Assert.DoesNotContain(result.Errors, error => error.Code == 40004);
        Assert.DoesNotContain(result.Errors, error => error.Code == 50002);
    }

    [Fact]
    public async Task Match_RunsOnce_ForTheSameCodeVersionAndType()
    {
        var matcher = new CountingMatcher();
        using var provider = BuildWithBodies(new PortLog(), services => services.AddSingleton<IContractMatcher>(matcher));

        await ExecuteAsync<NoteOutput>(provider, "k-1", RenamedText);
        await ExecuteAsync<NoteOutput>(provider, "k-2", RenamedText);

        Assert.Equal(1, matcher.Rounds);
    }

    private static Microsoft.Extensions.DependencyInjection.ServiceProvider BuildWithBodies(
        PortLog log, Action<IServiceCollection>? configure = null) =>
        Build(log, NoteRow() with { InputSchema = TextSchema }, configure: services =>
        {
            services
                .AddBksTransaction<NoteInput, ExtraEnvelope, NoteOutput>(WithExtra, body => body
                    .Envelope((seed, input) => new ExtraEnvelope(seed, input)).Executor<BodyExecutor<ExtraEnvelope>>())
                .AddBksTransaction<NoteInput, CountEnvelope, NoteOutput>(WithoutText, body => body
                    .Envelope((seed, input) => new CountEnvelope(seed)).Executor<BodyExecutor<CountEnvelope>>())
                .AddBksTransaction<NoteInput, RenamedEnvelope, NoteOutput>(RenamedText, body => body
                    .Envelope((seed, input) => new RenamedEnvelope(seed, input)).Executor<BodyExecutor<RenamedEnvelope>>());
            configure?.Invoke(services);
        });

    internal sealed class ExtraEnvelope(BksEnvelopeSeed seed, NoteInput input) : BksTransactionEnvelope<NoteOutput>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { input.Text, Extra = 1 });
    }

    internal sealed class CountEnvelope(BksEnvelopeSeed seed) : BksTransactionEnvelope<NoteOutput>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { Count = 1 });
    }

    internal sealed class RenamedEnvelope(BksEnvelopeSeed seed, NoteInput input) : BksTransactionEnvelope<NoteOutput>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new RenamedBody(input.Text));
    }

    internal sealed record RenamedBody([property: JsonPropertyName("text")] string Body);

    internal sealed class BodyExecutor<TEnvelope> : BksTransactionalExecutor<TEnvelope, NoteOutput, NoteOutput>
        where TEnvelope : BksTransactionEnvelope<NoteOutput>
    {
        protected override Task<BksResult<NoteOutput>> ApplyRuleAsync(TEnvelope envelope, NoteOutput validation, System.Threading.CancellationToken ct) =>
            Task.FromResult(BksResult<NoteOutput>.Success(validation));
    }

    private sealed class CountingMatcher : IContractMatcher
    {
        public int Rounds { get; private set; }

        public Task<IReadOnlyList<BksError>> MatchAsync(string inputSchema, Type bodyType, System.Threading.CancellationToken ct)
        {
            Rounds++;
            return Task.FromResult<IReadOnlyList<BksError>>([]);
        }
    }
}
