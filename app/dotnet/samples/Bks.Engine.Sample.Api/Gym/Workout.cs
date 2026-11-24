using System.Collections.Generic;

namespace Bks.Engine.Sample.Api.Gym;

/// <summary>O treino do dia.</summary>
public sealed record Workout(int Weekday, string Title, IReadOnlyList<string> Exercises);
