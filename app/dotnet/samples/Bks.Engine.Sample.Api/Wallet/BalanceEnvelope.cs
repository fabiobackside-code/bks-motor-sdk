using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>O envelope da consulta de saldo.</summary>
public sealed class BalanceEnvelope(BksEnvelopeSeed seed, BalanceInput input) : BksTransactionEnvelope<AccountBalance>(seed)
{
    /// <summary>O que o cliente mandou.</summary>
    public BalanceInput Input { get; } = input;

    /// <summary>A entrada vai à <c>spt</c> como veio do cliente.</summary>
    public override BksActionMessage ToInputMessage() => BksActionMessage.From(Input);
}
