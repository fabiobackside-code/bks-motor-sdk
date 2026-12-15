using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>O envelope da validação de senha.</summary>
public sealed class PasswordEnvelope(BksEnvelopeSeed seed, PasswordInput input) : BksTransactionEnvelope<PasswordCheck>(seed)
{
    /// <summary>O que o cliente mandou.</summary>
    public PasswordInput Input { get; } = input;

    /// <summary>A entrada vai à <c>spt</c> como veio do cliente.</summary>
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(Input);
}
