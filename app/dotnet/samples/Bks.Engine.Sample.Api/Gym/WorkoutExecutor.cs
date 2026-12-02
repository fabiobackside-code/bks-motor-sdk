using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Gym;

/// <summary>Consulta o treino do dia.</summary>
public sealed class WorkoutExecutor : BksTransactionalExecutor<WorkoutEnvelope, Workout, Workout>
{
    /// <summary>Devolve a validação como veio: o <c>Validate</c> da consulta não traz dado.</summary>
    protected override Task<BksResult<Workout>> ApplyRuleAsync(WorkoutEnvelope envelope, Workout validation, CancellationToken ct) =>
        Task.FromResult(BksResult<Workout>.Success(validation));
}
