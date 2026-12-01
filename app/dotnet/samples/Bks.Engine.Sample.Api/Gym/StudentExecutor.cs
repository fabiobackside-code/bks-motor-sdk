using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Gym;

/// <summary>Cadastra o aluno; a regra da idade mínima é da aplicação.</summary>
public sealed class StudentExecutor : BksTransactionalExecutor<StudentEnvelope, StudentCreated, StudentCreated>
{
    /// <summary>A idade mínima do aluno na data de referência.</summary>
    public const int MinimumAge = 14;

    /// <summary>O código da recusa do aluno abaixo da idade mínima.</summary>
    public const int TooYoungCode = 62201;

    /// <summary>Recusa o aluno abaixo da idade mínima na data de referência da transação.</summary>
    protected override Task<BksResult<StudentCreated>> ApplyRuleAsync(
        StudentEnvelope envelope, StudentCreated validation, CancellationToken ct)
    {
        var today = envelope.Context.ReferenceDate ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var result = envelope.Input.BirthDate.AddYears(MinimumAge) <= today
            ? BksResult<StudentCreated>.Success(validation)
            : BksResult<StudentCreated>.Failure(new BksError(
                BksErrorType.Business, BksErrorOrigin.Application, TooYoungCode, $"O aluno precisa ter ao menos {MinimumAge} anos."));
        return Task.FromResult(result);
    }
}
