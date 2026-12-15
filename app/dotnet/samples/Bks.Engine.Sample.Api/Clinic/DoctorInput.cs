namespace Bks.Engine.Sample.Api.Clinic;

/// <summary>O médico a cadastrar, pelo registro profissional.</summary>
public sealed record DoctorInput(string Registry, string Name);
