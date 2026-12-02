using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Wallet;

/// <summary>Valida a senha; a comparação com o hash é da <c>spt</c>.</summary>
public sealed class PasswordExecutor : BksTransactionalExecutor<PasswordEnvelope, PasswordCheck, PasswordCheck>
{
    /// <summary>Devolve a validação como veio: o <c>Validate</c> da consulta não traz dado.</summary>
    protected override Task<BksResult<PasswordCheck>> ApplyRuleAsync(PasswordEnvelope envelope, PasswordCheck validation, CancellationToken ct) =>
        Task.FromResult(BksResult<PasswordCheck>.Success(validation));
}
