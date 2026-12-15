namespace Bks.Engine.Sample.Api.Clinic;

/// <summary>O registro do médico da agenda; nulo traz a agenda de todos.</summary>
public sealed record ScheduleInput(string? Registry);
