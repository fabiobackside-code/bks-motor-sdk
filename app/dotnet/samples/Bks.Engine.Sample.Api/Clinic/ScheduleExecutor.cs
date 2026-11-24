using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Clinic;

/// <summary>Consulta a agenda.</summary>
public sealed class ScheduleExecutor : BksTransactionalExecutor<ScheduleEnvelope, Schedule, Schedule>
{
    /// <summary>Devolve o que o <c>Validate</c> trouxe.</summary>
    protected override Task<BksResult<Schedule>> ApplyRuleAsync(ScheduleEnvelope envelope, Schedule validation, CancellationToken ct) =>
        Task.FromResult(BksResult<Schedule>.Success(validation));
}
