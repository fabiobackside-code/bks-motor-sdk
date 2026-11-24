using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Gym;

/// <summary>O envelope do cadastro de aluno.</summary>
public sealed class StudentEnvelope(BksEnvelopeSeed seed, StudentInput input) : BksTransactionEnvelope<StudentCreated>(seed)
{
    /// <summary>O que o cliente mandou.</summary>
    public StudentInput Input { get; } = input;

    /// <summary>A entrada vai à <c>spt</c> como veio do cliente.</summary>
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(Input);
}
