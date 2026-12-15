using Bks.Engine.Hosting;
using Bks.Engine.Sample.Api.Transactions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Sample.Api.Gym;

/// <summary>A academia: cadastrar aluno e consultar o treino do dia.</summary>
public static class GymModule
{
    /// <summary>Cadastrar o aluno, com a regra no <c>ApplyRuleAsync</c>.</summary>
    public const string StudentCreate = "GYM.STUDENT.CREATE";

    /// <summary>Consultar o treino do dia.</summary>
    public const string WorkoutGet = "GYM.WORKOUT.GET";

    private const string Channel = "gym";

    /// <summary>Registra as transações do domínio.</summary>
    public static IServiceCollection AddGym(this IServiceCollection services) =>
        services
            .AddBksTransaction<StudentInput, StudentEnvelope, StudentCreated>(StudentCreate, transaction => transaction
                .Envelope((seed, input) => new StudentEnvelope(seed, input)).Executor<StudentExecutor>())
            .AddBksTransaction<WorkoutInput, WorkoutEnvelope, Workout>(WorkoutGet, transaction => transaction
                .Envelope((seed, input) => new WorkoutEnvelope(seed, input)).Executor<WorkoutExecutor>());

    /// <summary>Mapeia um <c>POST</c> por transação no grupo <c>/gym</c>.</summary>
    public static void MapGym(this WebApplication app)
    {
        var group = app.MapGroup("/gym");
        group.MapTransaction<StudentInput, StudentCreated>("/students", Channel, StudentCreate, KeyRule.Required);
        group.MapTransaction<WorkoutInput, Workout>("/workout", Channel, WorkoutGet, KeyRule.None);
    }
}
