using System.Collections.Generic;
using System.Linq;

namespace Bks.Engine.Domain.Core.Pipeline;

/// <summary>Preenche a origem do erro de uma etapa em código com o nome da classe dela.</summary>
internal static class StepSource
{
    public static BksResult<T> Mark<T>(BksResult<T> result, object step) =>
        result.IsSuccess ? result : BksResult<T>.Failure([.. Mark(result.Errors, step)]);

    public static IReadOnlyList<BksError> Mark(IReadOnlyList<BksError> errors, object step) =>
        [.. errors.Select(error => error with { Source = error.Source ?? step.GetType().Name })];
}
