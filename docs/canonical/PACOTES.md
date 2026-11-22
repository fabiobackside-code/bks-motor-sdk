# PACOTES — bks-motor-sdk

Documento normativo da baseline de pacotes e das referências permitidas por papel de pasta. A guarda
de baseline e as guardas de pureza e de fronteira leem as tabelas abaixo; o teste não guarda cópia
delas. Pacote novo entra aqui **antes** de entrar no `.csproj`, com aprovação do autor.

As tabelas têm forma fixa: o leitor das guardas depende dos títulos de seção e das colunas.

## Pacotes por projeto

Versão "a fixar" quer dizer que o pacote está aprovado e só entra no `.csproj` quando a FEAT que o usa
escrever a versão aqui.

### Bks.Engine

| Pacote | Versão | Fonte |
|---|---|---|
| `OpenTelemetry.Api.ProviderBuilderExtensions` | 1.19.1 | RN25, ADR-020 |
| `OpenTelemetry.Extensions.Hosting` | 1.19.1 | RN25, ADR-020 |
| `OpenTelemetry.Exporter.OpenTelemetryProtocol` | 1.19.1 | RN25, ADR-020 |
| `NJsonSchema` | 11.6.1 | RN19, ADR-053; MIT; traz `Newtonsoft.Json` por transitividade; versão aprovada pelo autor em 2026-11-17 |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.14 | RN26, ADR-031; versão aprovada pelo autor em 2026-10-28 |
| `Microsoft.Extensions.Options` | a fixar | RN26, ADR-031 |
| `Dapper` | 2.1.89 | RN18, ADR-033; Apache-2.0; versão aprovada pelo autor em 2026-11-17 |
| `Npgsql` | 10.0.3 | RN18, ADR-033; versão aprovada pelo autor em 2026-10-28 |

### Bks.Engine.Tests

| Pacote | Versão | Fonte |
|---|---|---|
| `xunit.v3` | 4.0.1 | RN29; versão aprovada pelo autor em 2026-10-12 |
| `xunit.runner.visualstudio` | 4.0.0 | RN29; versão aprovada pelo autor em 2026-10-12 |
| `Microsoft.NET.Test.Sdk` | 18.10.1 | RN29; versão aprovada pelo autor em 2026-10-12 |
| `Microsoft.Extensions.DependencyInjection` | 10.0.14 | ADR-047; versão aprovada pelo autor em 2026-10-28 |
| `Testcontainers.PostgreSql` | 4.16.0 | RN30, ADR-049; versão aprovada pelo autor em 2026-11-17 |
| `Npgsql` | 10.0.3 | RN30, ADR-049; versão aprovada pelo autor em 2026-11-17 |

### Proibidos

| Pacote | Motivo | Fonte |
|---|---|---|
| `FluentAssertions` | licença comercial a partir da v8 | RN29 |
| `JsonSchema.Net` | binário do NuGet exige taxa de manutenção | ADR-053 |
| `Microsoft.Data.SqlClient` | SQL Server só na F6 | ADR-035 |
| `Testcontainers.MsSql` | SQL Server só na F6 | ADR-035 |
| `StackExchange.Redis` | o motor fala com cache só pela porta `IBksIdempotencyCache`; o adapter é do consumidor | ADR-040 |
| `Microsoft.Extensions.Caching.Abstractions` | o motor não usa `IDistributedCache` | ADR-040 |

## Referências por papel de pasta

Pasta relativa a `src/Bks.Engine/`. Um arquivo pertence ao papel da pasta mais específica que o
contém. Referência é prefixo de namespace de `using`: `Npgsql` cobre `Npgsql` e `Npgsql.*`. Cada
papel acrescenta ao do código que executa transação.

| Papel | Pastas | Referências permitidas |
|---|---|---|
| código que executa transação | `**` | `System`, `Bks.Engine` |
| composição | `Hosting/**` | `OpenTelemetry`, `Microsoft.Extensions` |
| abertura da sessão | `Internal/Session/**` | `Microsoft.Extensions.DependencyInjection` |
| adaptador PostgreSQL | `Internal/Database/PostgreSql/**` | `Npgsql`, `Dapper`, `System.Data` |
| contrato JSON Schema | `Internal/Contract/**` | `NJsonSchema` |

`NJsonSchema` fica confinado ao contrato. O `JsonSchema.Net` saiu: o binário publicado exige taxa de
manutenção.

## Fronteira de transporte

Namespaces cujo uso a guarda de fronteira confina, valendo também para `using static` e alias.

| Namespace | Onde é permitido | Fonte |
|---|---|---|
| `System.Net.Http` | em nenhuma pasta | NF1 |
| `Microsoft.AspNetCore` | em nenhuma pasta | NF1 |
| `Npgsql` | `Internal/Database/PostgreSql/**` | ADR-033, ADR-035 |
| `Dapper` | `Internal/Database/PostgreSql/**` | ADR-033, ADR-035 |
| `System.Data` | `Internal/Database/PostgreSql/**` | ADR-033, ADR-035 |
| `Bks.Engine.Internal.Database` | `Internal/Database/**`, `Hosting/**` | ADR-035 |

## Exceção nomeada

| Namespace | Onde é permitido | Por quê | Fonte |
|---|---|---|---|
| `OpenTelemetry.Exporter` | `Hosting/**` | o transporte OTLP é do SDK de telemetria, nunca chamado pelo código do motor | ADR-020 |
