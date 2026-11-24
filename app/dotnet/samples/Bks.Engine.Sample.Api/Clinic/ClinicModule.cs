using Bks.Engine.Hosting;
using Bks.Engine.Sample.Api.Transactions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Bks.Engine.Sample.Api.Clinic;

/// <summary>A clínica: cadastrar médico e consultar a agenda.</summary>
public static class ClinicModule
{
    /// <summary>Cadastrar o médico, com a regra na <c>spt</c>.</summary>
    public const string DoctorCreate = "CLINIC.DOCTOR.CREATE";

    /// <summary>Consultar a agenda de um médico ou de todos.</summary>
    public const string ScheduleGet = "CLINIC.SCHEDULE.GET";

    private const string Channel = "clinic";

    /// <summary>Registra as transações do domínio.</summary>
    public static IServiceCollection AddClinic(this IServiceCollection services) =>
        services
            .AddBksTransaction<DoctorInput, DoctorEnvelope, DoctorCreated>(DoctorCreate, transaction => transaction
                .Envelope((seed, input) => new DoctorEnvelope(seed, input)).Executor<DoctorExecutor>())
            .AddBksTransaction<ScheduleInput, ScheduleEnvelope, Schedule>(ScheduleGet, transaction => transaction
                .Envelope((seed, input) => new ScheduleEnvelope(seed, input)).Executor<ScheduleExecutor>());

    /// <summary>Mapeia um <c>POST</c> por transação no grupo <c>/clinic</c>.</summary>
    public static void MapClinic(this WebApplication app)
    {
        var group = app.MapGroup("/clinic");
        group.MapTransaction<DoctorInput, DoctorCreated>("/doctors", Channel, DoctorCreate, KeyRule.Required);
        group.MapTransaction<ScheduleInput, Schedule>("/schedule", Channel, ScheduleGet, KeyRule.None);
    }
}
