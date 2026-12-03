using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
using Bks.Engine.Tests.Internal.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Bks.Engine.Tests.Sessions.Transactions;

public sealed class ActionMessageTests
{
    [Fact]
    public void From_RefusesAString()
    {
        Assert.Throws<ArgumentException>(() => BksActionMessage.From("olá"));
    }

    [Fact]
    public void From_RefusesTheEnvelopeItself()
    {
        var envelope = new NoteEnvelope(new BksEnvelopeSeed(NoteContext(), "SAMPLE.NOTE"), "olá");

        Assert.Throws<ArgumentException>(() => BksActionMessage.From(envelope));
    }

    [Fact]
    public void From_KeepsARecordBody()
    {
        var body = new NoteBody("olá");

        Assert.Same(body, BksActionMessage.From(body).Body);
    }

    [Fact]
    public void Surface_HasNoObjectParameter_AndFromIsGenericNotNull()
    {
        var methods = typeof(BksActionMessage).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);

        Assert.DoesNotContain(methods, method => method.GetParameters().Any(parameter => parameter.ParameterType == typeof(object)));
        var from = Assert.Single(methods, method => method.Name == nameof(BksActionMessage.From));
        Assert.True(from.IsGenericMethodDefinition, "From não é genérico");
        Assert.Equal((byte?)1, NullableAnnotation(from.GetGenericArguments()[0], from));
    }

    [Fact]
    public void DefaultConfirmMessage_OverAnUnconstrainedOutput_CarriesTheOutput()
    {
        var output = new NoteOutput(41);
        var envelope = new OpenEnvelope<NoteOutput>(new BksEnvelopeSeed(NoteContext(), "SAMPLE.NOTE"));

        Assert.Same(output, envelope.ToConfirmMessage(output).Body);
    }

    [Fact]
    public async Task From_KeepsAValueBody_AndTheMatchRefusesItAgainstAnObjectSchema()
    {
        var message = BksActionMessage.From(42);
        using var provider = PipelineTestKit.Build(new PortLog());
        using var scope = provider.CreateScope();

        var errors = await scope.ServiceProvider.GetRequiredService<MessageContract>().CheckAsync(PipelineTestKit.NoteRow(), message, CancellationToken.None);

        Assert.Equal(42, message.Body);
        Assert.Contains(errors, error => error.Code == BksErrorCodes.BodyTypeMismatch);
    }

    // O compilador marca notnull com o byte 1 no parâmetro ou, na falta dele, no contexto do método ou do tipo.
    private static byte? NullableAnnotation(Type parameter, MethodInfo method) =>
        Flag(parameter.CustomAttributes, "NullableAttribute")
        ?? Flag(method.CustomAttributes, "NullableContextAttribute")
        ?? Flag(method.DeclaringType!.CustomAttributes, "NullableContextAttribute");

    private static byte? Flag(System.Collections.Generic.IEnumerable<CustomAttributeData> attributes, string name) =>
        attributes.FirstOrDefault(attribute => attribute.AttributeType.Name == name)?.ConstructorArguments[0].Value switch
        {
            byte value => value,
            System.Collections.ObjectModel.ReadOnlyCollection<CustomAttributeTypedArgument> values => (byte)values[0].Value!,
            _ => null,
        };

    private static BksTransactionContext NoteContext() => new()
    {
        TenantId = "acme",
        UserId = "u-1",
        Channel = "wallet",
        ApproverId = null,
        DeviceId = "dev-1",
        TransactionCode = "SAMPLE.NOTE",
        IdempotencyKey = "k-1",
        ReferenceDate = new DateOnly(2026, 11, 23),
        CorrelationId = Guid.NewGuid(),
        TraceId = null,
        SpanId = null,
        Mode = BksExecutionMode.Complete,
    };

    private sealed record NoteOutput(long TransactionSeqLogId);

    private sealed record NoteBody(string Text);

    private sealed class OpenEnvelope<TOut>(BksEnvelopeSeed seed) : BksTransactionEnvelope<TOut>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new NoteBody("olá"));
    }

    private sealed class NoteEnvelope(BksEnvelopeSeed seed, string text) : BksTransactionEnvelope<NoteOutput>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { Text = text });
    }
}
