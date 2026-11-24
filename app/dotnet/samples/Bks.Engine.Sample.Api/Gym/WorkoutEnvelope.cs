using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Gym;

/// <summary>O envelope da consulta do treino do dia.</summary>
public sealed class WorkoutEnvelope(BksEnvelopeSeed seed, WorkoutInput input) : BksTransactionEnvelope<Workout>(seed)
{
    /// <summary>O que o cliente mandou.</summary>
    public WorkoutInput Input { get; } = input;

    /// <summary>A entrada vai à <c>spt</c> como veio do cliente.</summary>
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(Input);
}
