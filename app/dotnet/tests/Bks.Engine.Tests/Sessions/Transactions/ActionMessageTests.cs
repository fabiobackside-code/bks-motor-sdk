using System;
using Bks.Engine.Sessions.Transactions;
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

    private sealed record NoteOutput(long TransactionId);

    private sealed class NoteEnvelope(BksEnvelopeSeed seed, string text) : BksTransactionEnvelope<NoteOutput>(seed)
    {
        public override BksActionMessage ToInputMessage() => BksActionMessage.From(new { Text = text });
    }
}
