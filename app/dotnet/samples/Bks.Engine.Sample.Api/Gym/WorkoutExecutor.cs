using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Gym;

/// <summary>Consulta o treino do dia.</summary>
public sealed class WorkoutExecutor : BksTransactionalExecutor<WorkoutEnvelope, Workout, Workout>
{
    /// <summary>Devolve o que o <c>Validate</c> trouxe.</summary>
    protected override Task<BksResult<Workout>> ApplyRuleAsync(WorkoutEnvelope envelope, Workout validation, CancellationToken ct) =>
        Task.FromResult(BksResult<Workout>.Success(validation));
}
