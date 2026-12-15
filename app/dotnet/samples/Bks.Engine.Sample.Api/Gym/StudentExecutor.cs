using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;

namespace Bks.Engine.Sample.Api.Gym;

/// <summary>Cadastra o aluno; a regra da idade mínima é da aplicação.</summary>
public sealed class StudentExecutor : BksTransactionalExecutor<StudentEnvelope, StudentValidation, StudentCreated>
{
    /// <summary>A idade mínima do aluno na data de referência.</summary>
    public const int MinimumAge = 14;

    /// <summary>O código da recusa do aluno abaixo da idade mínima.</summary>
    public const int TooYoungCode = 62201;

    /// <summary>Recusa o aluno abaixo da idade mínima na data de referência que a sessão recebeu do provedor.</summary>
    protected override Task<BksResult<StudentValidation>> ApplyRuleAsync(
        StudentEnvelope envelope, StudentValidation validation, CancellationToken ct)
    {
        var today = envelope.Context.ReferenceDate
            ?? throw new InvalidOperationException("O provedor de data de referência não está registrado.");
        var result = envelope.Input.BirthDate.AddYears(MinimumAge) <= today
            ? BksResult<StudentValidation>.Success(validation)
            : BksResult<StudentValidation>.Failure(new BksError(
                BksErrorType.Business, BksErrorOrigin.Application, TooYoungCode, $"O aluno precisa ter ao menos {MinimumAge} anos."));
        return Task.FromResult(result);
    }
}
