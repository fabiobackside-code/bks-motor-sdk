using System.Collections.Generic;

namespace Bks.Engine.Sample.Api.Clinic;

/// <summary>A agenda, em ordem de horário.</summary>
public sealed record Schedule(IReadOnlyList<Appointment> Appointments);
