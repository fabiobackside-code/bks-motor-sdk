using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Threading.Tasks;
using Bks.Engine.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Bks.Engine.Sample.Api.Transactions;

/// <summary>O que a API acrescenta à telemetria do motor: um span por rota, pai dos spans do motor, e um contador de chamadas.</summary>
public static class SampleTelemetry
{
    /// <summary>O nome da fonte de traces e do medidor da API.</summary>
    public const string Name = "Bks.Engine.Sample.Api";

    /// <summary>O contador de chamadas por canal, código, operação e status HTTP.</summary>
    public const string CallsInstrument = "sample.transaction.calls";

    private static readonly ActivitySource Source = new(Name);
    private static readonly Meter Meter = new(Name);
    private static readonly Counter<long> Calls = Meter.CreateCounter<long>(CallsInstrument, description: "Chamadas às rotas de transação da API.");

    /// <summary>Compõe a telemetria pelo motor e acrescenta a fonte e o medidor da API.</summary>
    public static IServiceCollection AddSampleTelemetry(this IServiceCollection services, IConfiguration configuration) =>
        services.AddBksEngineTelemetry(telemetry =>
        {
            telemetry.ServiceName = configuration["Sample:Telemetry:ServiceName"] ?? "bks-engine-sample-api";
            telemetry.Tracing = tracing => tracing.AddSource(Name);
            telemetry.Metrics = metrics => metrics.AddMeter(Name);
        });

    /// <summary>Envolve a rota num span da API com o canal, o código e a operação, e conta a chamada pelo status devolvido.</summary>
    public static RouteHandlerBuilder Traced(this RouteHandlerBuilder route, string channel, string code, string operation) =>
        route.AddEndpointFilter((context, next) => TraceAsync(context, next, new TracedRoute(channel, code, operation)));

    /// <summary>Roda a rota dentro do span da API; o status HTTP vai ao span e ao contador.</summary>
    public static async ValueTask<object?> TraceAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next, TracedRoute route)
    {
        var http = context.HttpContext;
        var template = (http.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? http.Request.Path.Value ?? string.Empty;
        using var activity = Source.StartActivity($"{http.Request.Method} {template}", ActivityKind.Server);
        activity?.SetTag("http.request.method", http.Request.Method);
        activity?.SetTag("http.route", template);
        activity?.SetTag("sample.channel", route.Channel);
        activity?.SetTag("sample.transaction.code", route.Code);
        activity?.SetTag("sample.operation", route.Operation);
        activity?.SetTag("sample.idempotency_key.present", http.Request.Headers.ContainsKey(TransactionEndpoints.KeyHeader));

        var result = await next(context);
        var status = (result as IStatusCodeHttpResult)?.StatusCode ?? StatusCodes.Status200OK;
        activity?.SetTag("http.response.status_code", status);
        activity?.SetStatus(status < StatusCodes.Status400BadRequest ? ActivityStatusCode.Unset : ActivityStatusCode.Error);
        Calls.Add(1, new KeyValuePair<string, object?>[]
        {
            new("sample.channel", route.Channel),
            new("sample.transaction.code", route.Code),
            new("sample.operation", route.Operation),
            new("http.response.status_code", status),
        });
        return result;
    }
}

/// <summary>O que identifica a rota no span e no contador da API.</summary>
public sealed record TracedRoute(string Channel, string Code, string Operation);
