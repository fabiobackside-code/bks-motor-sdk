using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace Bks.Engine.Sample.Api.Transactions;

/// <summary>A rota de uma transação: abre a sessão no canal do grupo, executa o código e devolve a saída ou a recusa.</summary>
public static class TransactionEndpoints
{
    /// <summary>O cabeçalho HTTP da chave de idempotência.</summary>
    public const string KeyHeader = "Idempotency-Key";

    /// <summary>Mapeia <c>POST {route}</c>, com a entrada no corpo e a saída em <c>200</c>; a recusa sai <c>422</c>.</summary>
    public static RouteHandlerBuilder MapTransaction<TIn, TOut>(
        this RouteGroupBuilder group, string route, string channel, string code, KeyRule key) =>
        group.MapPost(route, (TIn input, HttpRequest request, IBksSessionFactory sessions, ILoggerFactory loggers, CancellationToken ct) =>
            ExecuteAsync<TIn, TOut>(new TransactionCall<TIn>(code, channel, input, KeyOf(request, key)), request, sessions,
                loggers.CreateLogger(typeof(TransactionEndpoints)), ct));

    private static async Task<IResult> ExecuteAsync<TIn, TOut>(
        TransactionCall<TIn> call, HttpRequest request, IBksSessionFactory sessions, ILogger logger, CancellationToken ct)
    {
        var opened = await sessions.OpenAsync(RequestHeaders.ToHeader(request, call.Channel), ct);
        if (!opened.IsSuccess)
        {
            return FailureResults.From(opened.Errors, logger);
        }

        await using var session = opened.Value!;
        var result = await session.ExecuteAsync<TIn, TOut>(call.Code, call.Input, call.IdempotencyKey, ct);
        InMemoryIdempotencyCache.WarmFrom(request.HttpContext.RequestServices, session, call.Code, call.IdempotencyKey, result);
        return result.IsSuccess ? Results.Ok(result.Value) : FailureResults.From(result.Errors, logger);
    }

    private static string? KeyOf(HttpRequest request, KeyRule key) =>
        key == KeyRule.None ? null : RequestHeaders.Optional(request, KeyHeader);
}
