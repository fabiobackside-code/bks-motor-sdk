using System.Collections.Generic;
using System.Linq;
using Bks.Engine.Sessions.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Bks.Engine.Sample.Api.Transactions;

/// <summary>Política de exposição do exemplo: toda recusa sai 422, com a coleção de erros; a fonte fica no log.</summary>
public static class FailureResults
{
    /// <summary>A resposta HTTP de uma recusa do motor, com os erros na ordem em que ele os devolveu.</summary>
    public static IResult From(IReadOnlyList<BksError> errors, ILogger logger)
    {
        foreach (var error in errors)
        {
            logger.LogWarning(
                "Recusa {Code} ({Type}) em {Source}: {Message}",
                error.Code, error.Type, error.Source, error.Message);
        }

        var body = new FailureBody([.. errors.Select(error => new FailureItem(error.Code, error.Type.ToString(), error.Message))]);
        return Results.Json(body, statusCode: StatusCodes.Status422UnprocessableEntity);
    }
}

/// <summary>O corpo da recusa: os erros na ordem do motor.</summary>
public sealed record FailureBody(IReadOnlyList<FailureItem> Errors);

/// <summary>Um erro da recusa, sem a fonte, que fica no log.</summary>
public sealed record FailureItem(int Code, string Type, string Message);
