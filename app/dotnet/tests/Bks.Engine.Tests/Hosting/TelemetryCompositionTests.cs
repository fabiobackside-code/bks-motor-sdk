using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Bks.Engine.Diagnostics;
using Bks.Engine.Hosting;
using Bks.Engine.Internal.Domain;
using Bks.Engine.Tests.Diagnostics;
using Bks.Engine.Tests.Internal.Pipeline;
using Bks.Engine.Tests.Sessions;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Xunit;

namespace Bks.Engine.Tests.Hosting;

[Collection(nameof(TelemetryCollection))]
public sealed class TelemetryCompositionTests
{
    private const string ClientName = "Cliente.Teste";

    private static readonly CatalogEntry Query = PipelineTestKit.NoteRow(writesLog: false, usesIdempotency: false);

    [Fact]
    public async Task ComposedTelemetry_PutsClientAndEngineSpansInTheSameTrace_WithTheTenantInTheResource()
    {
        var exported = new ExportedSpans();
        using var provider = PipelineTestKit.Build(new PortLog(), Query, configure: services => Compose(services, exported));
        var tracer = provider.GetRequiredService<TracerProvider>();
        using var client = new ActivitySource(ClientName);

        using (client.StartActivity("cliente.pedido"))
        {
            var result = await PipelineTestKit.ExecuteAsync<PipelineTestKit.NoteOutput>(provider, null);
            Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(error => $"{error.Code} {error.Message}")));
        }

        tracer.ForceFlush();
        var root = Assert.Single(exported.Spans, span => span.Source.Name == ClientName);
        var execute = Assert.Single(exported.Spans, span => span.OperationName == BksDiagnostics.TransactionExecuteSpanName);
        Assert.Equal(root.TraceId, execute.TraceId);
        Assert.Equal(root.SpanId, execute.ParentSpanId);
        AssertResource(tracer.GetResource());
        AssertResource(provider.GetRequiredService<MeterProvider>().GetResource());
    }

    [Fact]
    public void WithoutComposition_NoProviderIsRegistered()
    {
        using var provider = PipelineTestKit.Build(new PortLog());

        Assert.Null(provider.GetService<TracerProvider>());
        Assert.Null(provider.GetService<MeterProvider>());
    }

    [Fact]
    public void Composition_WithoutTheEngine_IsRefused()
    {
        var services = new ServiceCollection();

        var refusal = Assert.Throws<BksCompositionException>(() => services.AddBksEngineTelemetry(t => t.ServiceName = "orders-api"));

        Assert.Contains("AddBksEngine", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Composition_Twice_IsRefused()
    {
        var services = new ServiceCollection().AddBksEngine(SessionTestKit.Options());
        services.AddBksEngineTelemetry(t => t.ServiceName = "orders-api");

        var refusal = Assert.Throws<BksCompositionException>(() => services.AddBksEngineTelemetry(t => t.ServiceName = "orders-api"));

        Assert.Contains("AddBksEngineTelemetry", refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Composition_WithEmptyServiceName_IsRefused(string serviceName)
    {
        var services = new ServiceCollection().AddBksEngine(SessionTestKit.Options());

        var refusal = Assert.Throws<BksCompositionException>(() => services.AddBksEngineTelemetry(t => t.ServiceName = serviceName));

        Assert.Contains(nameof(BksTelemetryOptions.ServiceName), refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Composition_KeepsTheServiceNameAsWritten()
    {
        using var provider = PipelineTestKit.Build(new PortLog(), Query, configure: services =>
            services.AddBksEngineTelemetry(t => t.ServiceName = " orders-api "));

        var resource = provider.GetRequiredService<TracerProvider>().GetResource();

        Assert.Equal(" orders-api ", Attribute(resource, "service.name"));
    }

    [Fact]
    public async Task ClientTracingAndMetrics_GoToTheSameProviders()
    {
        var exported = new ExportedSpans();
        var metrics = new List<Metric>();
        using var provider = PipelineTestKit.Build(new PortLog(), Query, configure: services => Compose(services, exported, metrics));
        var tracer = provider.GetRequiredService<TracerProvider>();
        var meterProvider = provider.GetRequiredService<MeterProvider>();
        using var client = new ActivitySource(ClientName);
        using var meter = new Meter(ClientName);
        meter.CreateCounter<long>("cliente.pedidos").Add(1);

        using (client.StartActivity("cliente.pedido"))
        {
            await PipelineTestKit.ExecuteAsync<PipelineTestKit.NoteOutput>(provider, null);
        }

        tracer.ForceFlush();
        meterProvider.ForceFlush();
        Assert.Contains(exported.Spans, span => span.Source.Name == ClientName);
        Assert.Contains(exported.Spans, span => span.Source.Name == BksDiagnostics.SourceName);
        Assert.Contains(metrics, metric => metric.Name == "cliente.pedidos");
        Assert.Contains(metrics, metric => metric.MeterName == BksDiagnostics.MeterName);
    }

    [Fact]
    public async Task ExporterWithoutCollector_DoesNotChangeTheResult()
    {
        using var provider = PipelineTestKit.Build(new PortLog(), Query, configure: services =>
            services.AddBksEngineTelemetry(t => t.ServiceName = "orders-api"));
        _ = provider.GetRequiredService<TracerProvider>();

        var result = await PipelineTestKit.ExecuteAsync<PipelineTestKit.NoteOutput>(provider, null);

        Assert.True(result.IsSuccess, string.Join("; ", result.Errors.Select(error => $"{error.Code} {error.Message}")));
    }

    [Fact]
    public void EngineProject_ReferencesTheTwoApprovedPackages()
    {
        var project = File.ReadAllText(Path.Combine(SourceRoot(), "src", "Bks.Engine", "Bks.Engine.csproj"));

        Assert.Contains("\"OpenTelemetry.Extensions.Hosting\" Version=\"1.19.1\"", project, StringComparison.Ordinal);
        Assert.Contains("\"OpenTelemetry.Exporter.OpenTelemetryProtocol\" Version=\"1.19.1\"", project, StringComparison.Ordinal);
    }

    private static void Compose(IServiceCollection services, ExportedSpans exported, List<Metric>? metrics = null) =>
        services.AddBksEngineTelemetry(telemetry =>
        {
            telemetry.ServiceName = "orders-api";
            telemetry.Tracing = tracing => tracing.AddSource(ClientName).AddProcessor(exported);
            telemetry.Metrics = meters =>
            {
                meters.AddMeter(ClientName);
                if (metrics is not null)
                {
                    meters.AddReader(new BaseExportingMetricReader(new CollectedMetrics(metrics)));
                }
            };
        });

    private static void AssertResource(Resource resource)
    {
        Assert.Equal("orders-api", Attribute(resource, "service.name"));
        Assert.Equal("acme", Attribute(resource, "bks.tenant.id"));
    }

    private static object? Attribute(Resource resource, string key) =>
        resource.Attributes.FirstOrDefault(pair => pair.Key == key).Value;

    private static string SourceRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Bks.Engine.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Bks.Engine.slnx não achado.");
    }

    private sealed class ExportedSpans : BaseProcessor<Activity>
    {
        public ConcurrentQueue<Activity> Spans { get; } = new();

        public override void OnEnd(Activity data) => Spans.Enqueue(data);
    }

    private sealed class CollectedMetrics(List<Metric> metrics) : BaseExporter<Metric>
    {
        public override ExportResult Export(in Batch<Metric> batch)
        {
            lock (metrics)
            {
                foreach (var metric in batch)
                {
                    metrics.Add(metric);
                }
            }

            return ExportResult.Success;
        }
    }
}
