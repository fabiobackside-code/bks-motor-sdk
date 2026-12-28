using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Bks.Engine.Sample.Api;

/// <summary>Rotas genéricas sobre a sessão do motor: o código da transação vem na rota, a entrada no corpo.</summary>
public static class TransactionEndpoints
{
    /// <summary>Mapeia as rotas de execução, consulta, decisão, estorno e leitura do log.</summary>
    public static void MapTransactions(this IEndpointRouteBuilder app)
    {
        app.MapPost("/transactions/{code}", static (HttpContext http, IBksEngine engine, string code) =>
            WithSessionAsync(http, engine, async (session, body, ct) => Reply(await session.ExecuteAsync(code, body, Key(http), ct))));

        app.MapPost("/queries/{code}", static (HttpContext http, IBksEngine engine, string code) =>
            WithSessionAsync(http, engine, async (session, body, ct) => Reply(await session.QueryAsync(code, body, ct))));

        app.MapPost("/prepared/confirm", static (HttpContext http, IBksEngine engine, long? authorizationCode, string? key) =>
            WithSessionAsync(http, engine, async (session, body, ct) => Reply(await session.ConfirmAsync(new(authorizationCode, key), body, ct))));

        app.MapPost("/prepared/undo", static (HttpContext http, IBksEngine engine, long? authorizationCode, string? key) =>
            WithSessionAsync(http, engine, async (session, body, ct) => Reply(await session.UndoAsync(new(authorizationCode, key), body, ct))));

        app.MapGet("/prepared", static (HttpContext http, IBksEngine engine, int? limit) =>
            WithSessionAsync(http, engine, async (session, _, ct) =>
            {
                var open = await session.ListPreparedAsync(limit ?? 100, ct);
                return open.IsSuccess ? Results.Ok(open.Value) : Problem(open.Errors);
            }));

        app.MapPost("/reversals/{code}/{authorizationCode:long}", static (HttpContext http, IBksEngine engine, string code, long authorizationCode) =>
            WithSessionAsync(http, engine, async (session, body, ct) => Reply(await session.ReverseAsync(code, authorizationCode, body, Key(http), ct))));

        app.MapGet("/transactions", static (HttpContext http, IBksEngine engine, long? authorizationCode, string? key) =>
            WithSessionAsync(http, engine, async (session, _, ct) =>
            {
                var found = await session.FindTransactionAsync(new(authorizationCode, key), ct);
                return !found.IsSuccess ? Problem(found.Errors) : found.Value is null ? Results.NotFound() : Results.Ok(found.Value);
            }));
    }

    private static async Task<IResult> WithSessionAsync(HttpContext http, IBksEngine engine, Func<IBksSession, BksPayload, CancellationToken, Task<IResult>> run)
    {
        var ct = http.RequestAborted;
        var headers = http.Request.Headers;
        var opened = await engine.OpenSessionAsync(new BksSessionRequest
        {
            TenantId = headers["X-Tenant"].ToString(),
            UserId = headers["X-User"].ToString(),
            Channel = headers["X-Channel"] is { Count: > 0 } channel ? channel.ToString() : "api",
            ApproverId = Optional(headers["X-Approver"].ToString()),
            DeviceId = Optional(headers["X-Device"].ToString()),
            ReferenceDate = DateOnly.TryParse(headers["X-Reference-Date"].ToString(), out var date) ? date : null,
            CorrelationId = Guid.TryParse(headers["X-Correlation-Id"].ToString(), out var correlation) ? correlation : null,
            Custom = Optional(headers["X-Agency"].ToString()) is { } agency ? BksPayload.From(new { agency }) : null,
        }, ct);
        if (!opened.IsSuccess)
        {
            return Problem(opened.Errors);
        }

        await using var session = opened.Value!;
        using var reader = new StreamReader(http.Request.Body);
        var text = await reader.ReadToEndAsync(ct);
        return await run(session, BksPayload.Parse(text.Length == 0 ? "{}" : text), ct);
    }

    private static string Key(HttpContext http) => http.Request.Headers["Idempotency-Key"].ToString();

    private static string? Optional(string value) => value.Length == 0 ? null : value;

    private static IResult Reply(BksResult<BksReply> result) => result.IsSuccess
        ? Results.Ok(new
        {
            result.Value!.AuthorizationCode,
            Status = result.Value.Status.ToString(),
            result.Value.IsReplay,
            result.Value.PostProcessingFailed,
            Output = JsonNode.Parse(result.Value.Output.Json),
        })
        : Problem(result.Errors);

    private static IResult Problem(IReadOnlyList<BksError> errors) => Results.Json(
        new { Errors = errors.Select(static error => new { Kind = error.Kind.ToString(), error.Code, error.Message, error.Field }) },
        statusCode: errors[0].Kind switch
        {
            BksErrorKind.Input => StatusCodes.Status400BadRequest,
            BksErrorKind.Access => StatusCodes.Status403Forbidden,
            BksErrorKind.Conflict => StatusCodes.Status409Conflict,
            BksErrorKind.Business => StatusCodes.Status422UnprocessableEntity,
            _ => StatusCodes.Status503ServiceUnavailable,
        });
}
