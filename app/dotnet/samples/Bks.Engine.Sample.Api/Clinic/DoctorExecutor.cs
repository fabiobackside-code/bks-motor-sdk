using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Clinic;

/// <summary>Cadastra o médico; a regra do registro repetido é da <c>spt</c>, que o catálogo declara.</summary>
public sealed class DoctorExecutor : BksTransactionalExecutor<DoctorEnvelope, DoctorValidation, DoctorCreated>
{
    /// <summary>Devolve o que o <c>Validate</c> trouxe.</summary>
    protected override Task<BksResult<DoctorValidation>> ApplyRuleAsync(DoctorEnvelope envelope, DoctorValidation validation, CancellationToken ct) =>
        Task.FromResult(BksResult<DoctorValidation>.Success(validation));
}
