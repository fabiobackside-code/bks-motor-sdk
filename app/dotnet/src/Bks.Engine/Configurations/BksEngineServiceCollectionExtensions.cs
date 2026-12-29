using System;
using System.Reflection;
using Bks.Engine.Adapters.Outbound.Database.PostgreSql;
using Bks.Engine.Domain.Core.Catalog;
using Bks.Engine.Domain.Core.Contracts;
using Bks.Engine.Domain.Core.Pipeline;
using Bks.Engine.Domain.Core.Ports.Outbound;
using Bks.Engine.Domain.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Bks.Engine;

/// <summary>O registro do motor na aplicação.</summary>
public static class BksEngineServiceCollectionExtensions
{
    /// <summary>Registra o motor. Falha na subida se faltar banco, tenant, identidade ou autorização.</summary>
    public static IServiceCollection AddBksEngine(this IServiceCollection services, Action<BksEngineBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new BksEngineBuilder(services);
        configure(builder);
        builder.EnsureComplete();

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton(new EngineSource(Assembly.GetEntryAssembly()?.GetName().Name ?? "unknown"));
        services.AddSingleton<CatalogMemory>();
        services.AddSingleton<ContractRegistry>();
        services.AddSingleton<StepPlans>();
        services.AddSingleton<EntryLookupService>();
        services.AddSingleton<WriteService>();
        services.AddSingleton<DecisionService>();
        services.AddSingleton<QueryService>();
        services.AddSingleton<IBksEngine, Domain.Core.Sessions.BksEngine>();
        return services;
    }
}

/// <summary>A infraestrutura do motor. A transação vem do catálogo; aqui só entra a que tem etapa em código.</summary>
public sealed class BksEngineBuilder
{
    private readonly IServiceCollection services;

    internal BksEngineBuilder(IServiceCollection services) => this.services = services;

    /// <summary>Usa PostgreSQL.</summary>
    public BksEngineBuilder UsePostgreSql()
    {
        services.TryAddSingleton<IEngineDatabaseFactory, PostgreSqlDatabaseFactory>();
        return this;
    }

    /// <summary>O nome da API ou do Worker que hospeda o motor, no contexto de toda transação.</summary>
    public BksEngineBuilder SourceSystem(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        services.Replace(ServiceDescriptor.Singleton(new EngineSource(name)));
        return this;
    }

    /// <summary>Quem diz o banco de cada tenant.</summary>
    public BksEngineBuilder Tenants<T>() where T : class, IBksTenantDirectory => Port<IBksTenantDirectory, T>();

    /// <summary>Quem confirma a identidade.</summary>
    public BksEngineBuilder Identity<T>() where T : class, IBksIdentityResolver => Port<IBksIdentityResolver, T>();

    /// <summary>Quem autoriza cada código.</summary>
    public BksEngineBuilder Authorization<T>() where T : class, IBksAuthorizer => Port<IBksAuthorizer, T>();

    /// <summary>Registra o contrato de procedures que já existem com outra assinatura.</summary>
    public BksEngineBuilder Contract<T>() where T : BksTransactionContract
    {
        services.AddSingleton<BksTransactionContract, T>();
        return this;
    }

    /// <summary>Registra as etapas em código de uma transação, que no catálogo leva a marca <c>requiresCode</c>.</summary>
    public BksEngineBuilder Transaction(int code, Action<BksTransactionBuilder> configure)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(code);
        ArgumentNullException.ThrowIfNull(configure);
        foreach (var service in services)
        {
            if (service.ImplementationInstance is StepPlan known && known.Code == code)
            {
                throw new InvalidOperationException($"As etapas de {code} foram registradas mais de uma vez.");
            }
        }

        var builder = new BksTransactionBuilder(code, services);
        configure(builder);
        services.AddSingleton(builder.Build());
        return this;
    }

    internal void EnsureComplete()
    {
        Require<IEngineDatabaseFactory>("UsePostgreSql()");
        Require<IBksTenantDirectory>("Tenants<T>()");
        Require<IBksIdentityResolver>("Identity<T>()");
        Require<IBksAuthorizer>("Authorization<T>()");
    }

    private BksEngineBuilder Port<TPort, T>() where TPort : class where T : class, TPort
    {
        services.TryAddScoped<TPort, T>();
        return this;
    }

    private void Require<TPort>(string call)
    {
        foreach (var service in services)
        {
            if (service.ServiceType == typeof(TPort))
            {
                return;
            }
        }

        throw new InvalidOperationException($"O registro do motor precisa de {call}.");
    }
}

/// <summary>O nome de quem hospeda o motor.</summary>
internal sealed record EngineSource(string Name);
