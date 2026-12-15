using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Clinic;

/// <summary>O envelope da consulta da agenda.</summary>
public sealed class ScheduleEnvelope(BksEnvelopeSeed seed, ScheduleInput input) : BksTransactionEnvelope<Schedule>(seed)
{
    /// <summary>O que o cliente mandou.</summary>
    public ScheduleInput Input { get; } = input;

    /// <summary>A entrada vai à <c>spt</c> como veio do cliente.</summary>
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(Input);
}
