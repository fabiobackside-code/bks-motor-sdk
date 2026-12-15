using System;
using System.Linq;
using Bks.Engine.Diagnostics;
using Bks.Engine.Extensibility;
using Bks.Engine.Internal.Contract;
using Bks.Engine.Internal.Database.PostgreSql;
using Bks.Engine.Internal.Pipeline;
using Bks.Engine.Internal.Ports;
using Bks.Engine.Internal.Session;
using Bks.Engine.Sessions;
using Bks.Engine.Sessions.Transactions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Bks.Engine.Hosting;

/// <summary>Composição do motor no contêiner do host.</summary>
public static class BksEngineServiceCollectionExtensions
{
    private const int MinFailureCode = 60000;
    private const int MaxFailureCode = 69999;
    private const string TenantResourceAttribute = "bks.tenant.id";

    /// <summary>Compõe o motor com as options prontas, sem I/O; recusa options inválidas e a segunda chamada.</summary>
    public static IServiceCollection AddBksEngine(this IServiceCollection services, BksEngineOptions options)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(options);
        if (services.Any(descriptor => descriptor.ServiceType == typeof(BksEngineOptions)))
        {
            throw new BksCompositionException("AddBksEngine já foi chamado neste IServiceCollection.");
        }

        Validate(options);
        services.AddSingleton(options);
        services.AddSingleton<IConnectionPolicy>(ConnectionPolicyOf(options.Database));
        AdapterOf(services, options.Database);
        services.AddScoped<SessionConnectionSlot>();
        services.AddScoped<ISessionConnection>(provider => provider.GetRequiredService<SessionConnectionSlot>());
        services.AddSingleton<IBksSessionFactory, BksSessionFactory>();
        services.TryAddSingleton<IBksSecretProvider, InMemorySecretProvider>();
        services.TryAddScoped<IBksIdentityResolver, TrustedHostIdentityResolver>();
        services.TryAddScoped<IBksAuthorizer, TrustedHostAuthorizer>();
        services.AddSingleton<SchemaReader>();
        services.TryAddSingleton<IContractMatcher, ContractMatcher>();
        services.AddSingleton<MessageContract>();
        RegistryOf(services);
        services.ConfigureOpenTelemetryTracerProvider(builder => builder.AddSource(BksDiagnostics.SourceName));
        services.ConfigureOpenTelemetryMeterProvider(builder => builder.AddMeter(BksDiagnostics.MeterName));
        return services;
    }

    /// <summary>Compõe o OpenTelemetry pelo motor, com o tenant no recurso e a exportação OTLP; recusa sem o motor, duas vezes ou sem nome de serviço.</summary>
    public static IServiceCollection AddBksEngineTelemetry(this IServiceCollection services, Action<BksTelemetryOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        var engine = services.FirstOrDefault(descriptor => descriptor.ServiceType == typeof(BksEngineOptions))?.ImplementationInstance as BksEngineOptions
            ?? throw new BksCompositionException("AddBksEngineTelemetry exige AddBksEngine antes, no mesmo IServiceCollection.");
        if (services.Any(descriptor => descriptor.ServiceType == typeof(BksTelemetryOptions)))
        {
            throw new BksCompositionException("AddBksEngineTelemetry já foi chamado neste IServiceCollection.");
        }

        var telemetry = new BksTelemetryOptions();
        configure(telemetry);
        if (string.IsNullOrWhiteSpace(telemetry.ServiceName))
        {
            throw new BksCompositionException("BksTelemetryOptions.ServiceName não pode ser vazio.");
        }
        services.AddSingleton(telemetry);
        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(telemetry.ServiceName)
                .AddAttributes([new(TenantResourceAttribute, engine.TenantId)]))
            .WithTracing(tracing => telemetry.Tracing?.Invoke(tracing))
            .WithMetrics(metrics => telemetry.Metrics?.Invoke(metrics))
            .WithLogging()
            .UseOtlpExporter();
        return services;
    }

    /// <summary>Registra a transação do código, sem I/O; recusa o registro sem envelope, sem executor, com etapa repetida, com código repetido ou com ligação de estorno inválida.</summary>
    public static IServiceCollection AddBksTransaction<TIn, TEnvelope, TOut>(
        this IServiceCollection services,
        string code,
        Action<BksTransactionBuilder<TIn, TEnvelope, TOut>> configure)
        where TEnvelope : BksTransactionEnvelope<TOut>
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentNullException.ThrowIfNull(configure);

        var builder = new BksTransactionBuilder<TIn, TEnvelope, TOut>();
        configure(builder);
        var create = builder.Create ?? throw new BksCompositionException($"A transação {code} não declara o envelope.");
        var executor = builder.ExecutorType ?? throw new BksCompositionException($"A transação {code} não declara o executor.");
        var steps = StepsOf(code, builder);

        var registry = RegistryOf(services);
        if (registry.LinkRefusal(code, builder.ReversesCode) is { } refusal)
        {
            throw new BksCompositionException($"A transação de estorno {code} {refusal}.");
        }

        if (!registry.TryAdd(new TransactionRegistration<TIn, TEnvelope, TOut>(code, create, executor, builder.Rehydrate, builder.ReversesCode, steps)))
        {
            throw new BksCompositionException($"A transação {code} já foi registrada.");
        }

        AddScoped(services, executor, steps.ValidationType, steps.PostProcessingType);
        return services;
    }

    private static TransactionSteps StepsOf<TIn, TEnvelope, TOut>(string code, BksTransactionBuilder<TIn, TEnvelope, TOut> builder)
        where TEnvelope : BksTransactionEnvelope<TOut>
    {
        if (builder.DuplicateStep is { } duplicate)
        {
            throw new BksCompositionException($"A transação {code} declara {duplicate} mais de uma vez.");
        }

        return new TransactionSteps(builder.ValidationType, builder.PostProcessingType, builder.PostProcessingCritical);
    }

    private static void AddScoped(IServiceCollection services, params Type?[] types)
    {
        foreach (var type in types)
        {
            if (type is not null)
            {
                services.TryAddScoped(type);
            }
        }
    }

    /// <summary>Troca a porta de autorização pelo adaptador do consumidor, no tempo de vida que ele declarar.</summary>
    public static IServiceCollection AddBksAuthorizer<T>(this IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where T : class, IBksAuthorizer =>
        Replace<IBksAuthorizer, T>(services, lifetime);

    /// <summary>Troca a porta de segredo pelo adaptador do consumidor, no tempo de vida que ele declarar.</summary>
    public static IServiceCollection AddBksSecretProvider<T>(this IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where T : class, IBksSecretProvider =>
        Replace<IBksSecretProvider, T>(services, lifetime);

    /// <summary>Troca a porta de identidade pelo adaptador do consumidor, no tempo de vida que ele declarar.</summary>
    public static IServiceCollection AddBksIdentityResolver<T>(this IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where T : class, IBksIdentityResolver =>
        Replace<IBksIdentityResolver, T>(services, lifetime);

    /// <summary>Registra o provedor de data de referência, no tempo de vida que o consumidor declarar.</summary>
    public static IServiceCollection AddBksReferenceDateProvider<T>(this IServiceCollection services, ServiceLifetime lifetime = ServiceLifetime.Scoped)
        where T : class, IBksReferenceDateProvider =>
        Replace<IBksReferenceDateProvider, T>(services, lifetime);

    /// <summary>Registra o cache de idempotência do consumidor, que o motor só lê; o padrão é não crítico.</summary>
    public static IServiceCollection AddBksIdempotencyCache<TCache>(this IServiceCollection services, bool critical = false)
        where TCache : class, IBksIdempotencyCache
    {
        ArgumentNullException.ThrowIfNull(services);
        if (services.Any(descriptor => descriptor.ServiceType == typeof(IBksIdempotencyCache)))
        {
            throw new BksCompositionException("O cache de idempotência já foi registrado neste IServiceCollection.");
        }

        services.AddSingleton<IBksIdempotencyCache, TCache>();
        services.AddSingleton(new IdempotencyCacheRegistration(critical));
        return services;
    }

    private static IServiceCollection Replace<TPort, TAdapter>(IServiceCollection services, ServiceLifetime lifetime)
        where TPort : class
        where TAdapter : class, TPort
    {
        ArgumentNullException.ThrowIfNull(services);
        services.RemoveAll<TPort>();
        services.Add(ServiceDescriptor.Describe(typeof(TPort), typeof(TAdapter), lifetime));
        return services;
    }

    private static TransactionRegistry RegistryOf(IServiceCollection services)
    {
        var existing = services.FirstOrDefault(descriptor => descriptor.ServiceType == typeof(TransactionRegistry));
        if (existing?.ImplementationInstance is TransactionRegistry registry)
        {
            return registry;
        }

        var created = new TransactionRegistry();
        services.AddSingleton(created);
        return created;
    }

    private static void AdapterOf(IServiceCollection services, BksDatabase database)
    {
        if (database != BksDatabase.PostgreSql)
        {
            throw new BksCompositionException($"BksEngineOptions.Database {database} não tem adaptador.");
        }

        services.TryAddSingleton<IDatabaseConnector, PostgreSqlConnector>();
        services.TryAddScoped<ICatalogReader, PostgreSqlCatalogReader>();
        services.TryAddScoped<ISptRunner, PostgreSqlSptRunner>();
        services.TryAddScoped<IIdempotencyStore, PostgreSqlIdempotencyStore>();
        services.TryAddScoped<ITransactionLogReader, PostgreSqlTransactionLogReader>();
    }

    private static IConnectionPolicy ConnectionPolicyOf(BksDatabase database) => database switch
    {
        BksDatabase.PostgreSql => new PostgreSqlConnectionPolicy(),
        _ => throw new BksCompositionException($"BksEngineOptions.Database {database} não tem política de conexão."),
    };

    private static void Validate(BksEngineOptions options)
    {
        Require(!string.IsNullOrWhiteSpace(options.TenantId), nameof(BksEngineOptions.TenantId), "não pode ser vazio");
        Require(Enum.IsDefined(options.Database), nameof(BksEngineOptions.Database), "não é um banco conhecido");
        Require(!string.IsNullOrWhiteSpace(options.ConnectionSecretName), nameof(BksEngineOptions.ConnectionSecretName), "não pode ser vazio");
        Require(!string.IsNullOrWhiteSpace(options.DefaultFailureMessage), nameof(BksEngineOptions.DefaultFailureMessage), "não pode ser vazio");
        Require(
            options.DefaultFailureCode is >= MinFailureCode and <= MaxFailureCode,
            nameof(BksEngineOptions.DefaultFailureCode),
            $"tem de estar entre {MinFailureCode} e {MaxFailureCode}");
    }

    private static void Require(bool condition, string property, string reason)
    {
        if (!condition)
        {
            throw new BksCompositionException($"BksEngineOptions.{property} {reason}.");
        }
    }
}
