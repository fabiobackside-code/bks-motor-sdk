using System;
using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Clinic;

/// <summary>Uma consulta da agenda.</summary>
public sealed record Appointment(string Registry, string Patient, [property: JsonPropertyName("starts_at")] DateTimeOffset StartsAt);
