using System.Threading;
using System.Threading.Tasks;
using Bks.Engine.Sessions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;

namespace Bks.Engine.Sample.Api.Sessions;

/// <summary>Grupo de rotas de um domínio do exemplo, com o canal dele.</summary>
public static class SessionEndpoints
{
    /// <summary>Mapeia <c>POST {prefix}/session</c>, que abre a sessão no canal do grupo e a descarta.</summary>
    public static RouteGroupBuilder MapSessionGroup(this WebApplication app, string prefix, string channel)
    {
        var group = app.MapGroup(prefix);
        group.MapPost("/session", (HttpRequest request, IBksSessionFactory sessions, ILoggerFactory loggers, CancellationToken ct) =>
            OpenAsync(request, sessions, loggers.CreateLogger(typeof(SessionEndpoints)), channel, ct));
        return group;
    }

    private static async Task<IResult> OpenAsync(
        HttpRequest request,
        IBksSessionFactory sessions,
        ILogger logger,
        string channel,
        CancellationToken ct)
    {
        var opened = await sessions.OpenAsync(RequestHeaders.ToHeader(request, channel), ct);
        if (!opened.IsSuccess)
        {
            return FailureResults.From(opened.Errors, logger);
        }

        await opened.Value!.DisposeAsync();
        return Results.NoContent();
    }
}
