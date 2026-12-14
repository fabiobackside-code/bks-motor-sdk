using System;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Bks.Engine.Hosting;

/// <summary>O que o cliente entrega ao <c>AddBksEngineTelemetry</c>: o nome do serviço e o que ele acrescenta aos providers.</summary>
public sealed class BksTelemetryOptions
{
    /// <summary>Cria as options vazias; <see cref="ServiceName"/> é obrigatório.</summary>
    public BksTelemetryOptions()
    {
    }

    /// <summary>Nome do serviço no recurso dos providers; obrigatório.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>O que o cliente acrescenta ao provider de traces, como a instrumentação de HTTP.</summary>
    public Action<TracerProviderBuilder>? Tracing { get; set; }

    /// <summary>O que o cliente acrescenta ao provider de métricas.</summary>
    public Action<MeterProviderBuilder>? Metrics { get; set; }
}
