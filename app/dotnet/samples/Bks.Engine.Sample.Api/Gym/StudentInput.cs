using System;
using System.Text.Json.Serialization;

namespace Bks.Engine.Sample.Api.Gym;

/// <summary>O aluno a cadastrar.</summary>
public sealed record StudentInput(string Name, [property: JsonPropertyName("birth_date")] DateOnly BirthDate);
