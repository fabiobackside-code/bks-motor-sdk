using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>Consulta o saldo.</summary>
public sealed class BalanceExecutor : BksTransactionalExecutor<BalanceEnvelope, AccountBalance, AccountBalance>
{
    /// <summary>Devolve a validação como veio: o <c>Validate</c> da consulta não traz dado.</summary>
    protected override Task<BksResult<AccountBalance>> ApplyRuleAsync(BalanceEnvelope envelope, AccountBalance validation, CancellationToken ct) =>
        Task.FromResult(BksResult<AccountBalance>.Success(validation));
}
