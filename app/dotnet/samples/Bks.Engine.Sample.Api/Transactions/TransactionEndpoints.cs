using System;
using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Results;
using Bks.Engine.Sessions.Transactions;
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
                loggers.CreateLogger(typeof(TransactionEndpoints)), ct))
            .Traced(channel, code, "execute");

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

    /// <summary>Mapeia <c>POST {route}</c> que executa e deixa a transação pendente; não aquece o cache da chave.</summary>
    public static RouteHandlerBuilder MapPendingTransaction<TIn, TOut>(
        this RouteGroupBuilder group, string route, string channel, string code) =>
        group.MapPost(route, (TIn input, HttpRequest request, IBksSessionFactory sessions, ILoggerFactory loggers, CancellationToken ct) =>
            RunAsync(request, channel, sessions, loggers, ct, session =>
                session.ExecutePendingAsync<TIn, TOut>(code, input, RequestHeaders.Optional(request, KeyHeader), ct)))
            .Traced(channel, code, "execute_pending");

    /// <summary>Mapeia <c>POST {route}</c> que avalia a transação até a regra, sem gravar: <c>200</c> com verdadeiro ou a recusa.</summary>
    public static RouteHandlerBuilder MapEvaluation<TIn>(this RouteGroupBuilder group, string route, string channel, string code) =>
        group.MapPost(route, (TIn input, HttpRequest request, IBksSessionFactory sessions, ILoggerFactory loggers, CancellationToken ct) =>
            RunAsync(request, channel, sessions, loggers, ct, session => session.EvaluateAsync(code, input, ct)))
            .Traced(channel, code, "evaluate");

    /// <summary>Mapeia <c>POST {route}</c> com <c>{id}</c>, o NSU da pendente, que a confirma ou cancela.</summary>
    public static RouteHandlerBuilder MapDecision<TOut>(
        this RouteGroupBuilder group, string route, string channel, string code, Decision decision) =>
        group.MapPost(route, (long id, HttpRequest request, IBksSessionFactory sessions, ILoggerFactory loggers, CancellationToken ct) =>
            RunAsync(request, channel, sessions, loggers, ct, session =>
                Decide<TOut>(session, decision, new BksTransactionKey(id, code), RequestHeaders.Optional(request, KeyHeader), ct)))
            .Traced(channel, code, decision == Decision.Confirm ? "confirm" : "cancel");

    /// <summary>Mapeia <c>GET {route}</c> com <c>{id}</c>, o NSU, que apura o estado da transação sem gravar nada.</summary>
    public static RouteHandlerBuilder MapRecovery(this RouteGroupBuilder group, string route, string channel, string code) =>
        group.MapGet(route, (long id, HttpRequest request, IBksSessionFactory sessions, ILoggerFactory loggers, CancellationToken ct) =>
            RunAsync(request, channel, sessions, loggers, ct, session => ViewAsync(
                session.RecoverAsync(new BksTransactionKey(id, code), ct))))
            .Traced(channel, code, "recover");

    /// <summary>Mapeia <c>GET {route}</c> que apura o estado pela chave do cabeçalho <c>Idempotency-Key</c>.</summary>
    public static RouteHandlerBuilder MapRecoveryByKey(this RouteGroupBuilder group, string route, string channel, string code) =>
        group.MapGet(route, (HttpRequest request, IBksSessionFactory sessions, ILoggerFactory loggers, CancellationToken ct) =>
            RunAsync(request, channel, sessions, loggers, ct, session => ViewAsync(
                session.RecoverByKeyAsync(code, RequestHeaders.Optional(request, KeyHeader) ?? string.Empty, ct))))
            .Traced(channel, code, "recover_by_key");

    /// <summary>Mapeia <c>POST {route}</c> que encerra a execução de desfecho desconhecido da chave do cabeçalho.</summary>
    public static RouteHandlerBuilder MapCloseUnknown(this RouteGroupBuilder group, string route, string channel, string code) =>
        group.MapPost(route, (HttpRequest request, IBksSessionFactory sessions, ILoggerFactory loggers, CancellationToken ct) =>
            RunAsync(request, channel, sessions, loggers, ct, session => ViewAsync(
                session.CloseUnknownAsync(code, RequestHeaders.Optional(request, KeyHeader) ?? string.Empty, ct))))
            .Traced(channel, code, "close_unknown");

    /// <summary>Mapeia <c>POST {route}</c> com <c>{id}</c>, o NSU da original confirmada, que a estorna pelo código de estorno.</summary>
    public static RouteHandlerBuilder MapReversal<TIn, TOut>(
        this RouteGroupBuilder group, string route, string channel, string code, string originalCode) =>
        group.MapPost(route, (long id, TIn input, HttpRequest request, IBksSessionFactory sessions, ILoggerFactory loggers, CancellationToken ct) =>
            RunAsync(request, channel, sessions, loggers, ct, session =>
                session.ReverseAsync<TIn, TOut>(code, new BksTransactionKey(id, originalCode), input,
                    RequestHeaders.Optional(request, KeyHeader), ct)))
            .Traced(channel, code, "reverse");

    private static async Task<BksResult<TransactionStateView>> ViewAsync(Task<BksResult<BksTransactionState>> state)
    {
        var result = await state;
        return result.IsSuccess
            ? BksResult<TransactionStateView>.Success(TransactionStateView.From(result.Value!))
            : BksResult<TransactionStateView>.Failure(result.Errors);
    }

    private static Task<BksResult<TOut>> Decide<TOut>(
        IBksSession session, Decision decision, BksTransactionKey pending, string? key, CancellationToken ct) =>
        decision == Decision.Confirm
            ? session.ConfirmPendingAsync<TOut>(pending, key, ct)
            : session.CancelPendingAsync<TOut>(pending, key, ct);

    private static async Task<IResult> RunAsync<TOut>(
        HttpRequest request, string channel, IBksSessionFactory sessions, ILoggerFactory loggers, CancellationToken ct,
        Func<IBksSession, Task<BksResult<TOut>>> call)
    {
        var logger = loggers.CreateLogger(typeof(TransactionEndpoints));
        var opened = await sessions.OpenAsync(RequestHeaders.ToHeader(request, channel), ct);
        if (!opened.IsSuccess)
        {
            return FailureResults.From(opened.Errors, logger);
        }

        await using var session = opened.Value!;
        var result = await call(session);
        return result.IsSuccess ? Results.Ok(result.Value) : FailureResults.From(result.Errors, logger);
    }

    private static string? KeyOf(HttpRequest request, KeyRule key) =>
        key == KeyRule.None ? null : RequestHeaders.Optional(request, KeyHeader);
}
