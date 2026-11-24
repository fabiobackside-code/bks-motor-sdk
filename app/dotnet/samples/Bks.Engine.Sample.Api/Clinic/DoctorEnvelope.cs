using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Clinic;

/// <summary>O envelope do cadastro de médico.</summary>
public sealed class DoctorEnvelope(BksEnvelopeSeed seed, DoctorInput input) : BksTransactionEnvelope<DoctorCreated>(seed)
{
    /// <summary>O que o cliente mandou.</summary>
    public DoctorInput Input { get; } = input;

    /// <summary>A entrada vai à <c>spt</c> como veio do cliente.</summary>
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(Input);
}
