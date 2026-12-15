# PACOTES — bks-motor-sdk

Documento normativo da baseline de pacotes e das referências permitidas por papel de pasta. A guarda
de baseline e as guardas de pureza e de fronteira leem as tabelas abaixo; o teste não guarda cópia
delas. Pacote novo entra aqui **antes** de entrar no `.csproj`, com aprovação do autor.

As tabelas têm forma fixa: o leitor das guardas depende dos títulos de seção e das colunas.

## Pacotes por projeto

Versão "a fixar" quer dizer que o pacote está aprovado e só entra no `.csproj` quando a entrega que o usa
escrever a versão aqui.

### Bks.Engine

| Pacote | Versão | Fonte |
|---|---|---|
| `OpenTelemetry.Api.ProviderBuilderExtensions` | 1.19.1 | aprovado pelo autor |
| `OpenTelemetry.Extensions.Hosting` | 1.19.1 | aprovado pelo autor |
| `OpenTelemetry.Exporter.OpenTelemetryProtocol` | 1.19.1 | aprovado pelo autor |
| `NJsonSchema` | 11.6.1 | MIT; traz `Newtonsoft.Json` por transitividade; versão aprovada pelo autor em 2026-11-17 |
| `Microsoft.Extensions.DependencyInjection.Abstractions` | 10.0.14 | versão aprovada pelo autor em 2026-10-28 |
| `Microsoft.Extensions.Options` | a fixar | aprovado pelo autor |
| `Dapper` | 2.1.89 | Apache-2.0; versão aprovada pelo autor em 2026-11-17 |
| `Npgsql` | 10.0.3 | versão aprovada pelo autor em 2026-10-28 |

### Bks.Engine.Tests

| Pacote | Versão | Fonte |
|---|---|---|
| `xunit.v3` | 4.0.1 | versão aprovada pelo autor em 2026-10-12 |
| `xunit.runner.visualstudio` | 4.0.0 | versão aprovada pelo autor em 2026-10-12 |
| `Microsoft.NET.Test.Sdk` | 18.10.1 | versão aprovada pelo autor em 2026-10-12 |
| `Microsoft.Extensions.DependencyInjection` | 10.0.14 | versão aprovada pelo autor em 2026-10-28 |
| `Testcontainers.PostgreSql` | 4.16.0 | versão aprovada pelo autor em 2026-11-17 |
| `Npgsql` | 10.0.3 | versão aprovada pelo autor em 2026-11-17 |

### Proibidos

| Pacote | Motivo | Fonte |
|---|---|---|
| `FluentAssertions` | licença comercial a partir da v8 | aprovado pelo autor |
| `JsonSchema.Net` | binário do NuGet exige taxa de manutenção | aprovado pelo autor |
| `Microsoft.Data.SqlClient` | SQL Server fora do 1.0.0 | aprovado pelo autor |
| `Testcontainers.MsSql` | SQL Server fora do 1.0.0 | aprovado pelo autor |
| `StackExchange.Redis` | o motor fala com cache só pela porta `IBksIdempotencyCache`; o adapter é do consumidor | aprovado pelo autor |
| `Microsoft.Extensions.Caching.Abstractions` | o motor não usa `IDistributedCache` | aprovado pelo autor |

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
| `System.Net.Http` | em nenhuma pasta | aprovado pelo autor |
| `Microsoft.AspNetCore` | em nenhuma pasta | aprovado pelo autor |
| `Npgsql` | `Internal/Database/PostgreSql/**` | aprovado pelo autor |
| `Dapper` | `Internal/Database/PostgreSql/**` | aprovado pelo autor |
| `System.Data` | `Internal/Database/PostgreSql/**` | aprovado pelo autor |
| `Bks.Engine.Internal.Database` | `Internal/Database/**`, `Hosting/**` | aprovado pelo autor |

## Exceção nomeada

| Namespace | Onde é permitido | Por quê | Fonte |
|---|---|---|---|
| `OpenTelemetry.Exporter` | `Hosting/**` | o transporte OTLP é do SDK de telemetria, nunca chamado pelo código do motor | aprovado pelo autor |
