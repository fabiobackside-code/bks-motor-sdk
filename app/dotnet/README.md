# Bks.Engine

Componente .NET 10 que padroniza o fluxo transacional de APIs e serviços sobre banco relacional,
falando com o banco só por stored procedure. É biblioteca: não tem host nem ponto de entrada.

> Estado atual: as dez guardas de arquitetura, a composição do motor e a abertura da sessão existem,
> com telemetria. A transação está em construção.

## Motor e exemplo

Esta pasta tem duas coisas, e só uma delas é o produto:

| O que | Onde | Vai no pacote |
|---|---|---|
| o motor, `Bks.Engine` | `src/Bks.Engine/` | sim, é o pacote |
| os testes e as guardas | `tests/Bks.Engine.Tests/` | não |
| a API de exemplo | `samples/Bks.Engine.Sample.Api/` | não |

A API de exemplo existe só para teste manual da superfície pública, com três domínios de uso: carteira,
academia e clínica. Ela referencia o motor como projeto, sem `PackageReference`, e não vê os tipos
internos. O roteiro para subir a API está em `samples/Bks.Engine.Sample.Api/README.md`.

## Como compilar

```
dotnet build Bks.Engine.slnx
dotnet test Bks.Engine.slnx
dotnet pack Bks.Engine.slnx
```

O `pack` gera um único pacote, `Bks.Engine`, com um único assembly; a API de exemplo não gera pacote.

O `dotnet test` precisa de Docker. A suíte de `tests/Bks.Engine.Tests/Sql/` sobe um contêiner
`postgres:18-alpine` por execução, aplica os scripts e chama as rotinas por `Npgsql`. Sem Docker, esses
testes falham com a mensagem do Testcontainers; nunca são pulados.

## Estrutura

```
Bks.Engine.slnx
Directory.Build.props            Nullable, ImplicitUsings desligado, warning é erro
src/Bks.Engine/                  o componente — a pasta é o namespace; a raiz não tem código
tests/Bks.Engine.Tests/          testes; Architecture/ traz as guardas, PublicApi/ a lista aprovada da superfície
samples/Bks.Engine.Sample.Api/   a API de exemplo, fora do pacote
../sql/postgresql/               os scripts do esquema no PostgreSQL, entregues à parte do pacote
```

| Área | Papel |
|---|---|
| `Hosting` | o que o consumidor configura: registro do motor, options, troca das portas |
| `Diagnostics` | nomes da fonte de tracing e do medidor |
| `Sessions` | sessão, cabeçalho e identidade |
| `Sessions.Results` | resultado e erros |
| `Sessions.Transactions` | actions, estados, etapas e os executores que conduzem a transação |
| `Extensibility` | as portas que o consumidor implementa |
| `Internal` | o que não é público, uma pergunta por pasta: abertura da sessão, etapas, catálogo, portas internas, regras puras e o adaptador de banco |

## Composição

O host liga as options da configuração e as entrega prontas ao motor:

```csharp
var options = builder.Configuration.GetSection("Bks").Get<BksEngineOptions>()!;
builder.Services.AddBksEngine(options);
```

`TenantId` é obrigatório. As outras options têm padrão:

| Option | Padrão |
|---|---|
| `Database` | `PostgreSql` |
| `ExecutionTimeout` | 5 minutos |
| `ConnectionSecretName` | `"ConnectionString"` |
| `Secrets` | vazio |
| `DefaultFailureMessage` | `"Transação não concluída"` |
| `DefaultFailureCode` | `60999`, entre 60000 e 69999 |

Option inválida, ou uma segunda chamada de `AddBksEngine`, lança `BksCompositionException` na subida. A
composição não abre conexão nem cria provider de telemetria.

Cada porta tem um padrão e uma troca, encadeada em `AddBksEngine`. A troca aceita o tempo de vida que o
consumidor declarar, `Scoped` por padrão:

| Porta | Padrão | Troca |
|---|---|---|
| `IBksSecretProvider` | os segredos de `Secrets`, em memória | `AddBksSecretProvider<T>()` |
| `IBksIdentityResolver` | o host confiável: aceita o `UserId` do cabeçalho | `AddBksIdentityResolver<T>()` |
| `IBksReferenceDateProvider` | nenhum: a data fica nula | `AddBksReferenceDateProvider<T>()` |

```csharp
builder.Services.AddBksEngine(options)
    .AddBksSecretProvider<VaultSecretProvider>()
    .AddBksIdentityResolver<TokenIdentityResolver>()
    .AddBksReferenceDateProvider<CalendarDateProvider>();
```

A string de conexão vem só da porta de segredo. O segredo chega como `BksSecret`, que devolve `***` em
`ToString()`; o valor sai só por `Reveal()`.

## Sessão

Uma sessão por unidade de trabalho. O host monta o cabeçalho, abre a sessão e a descarta com
`await using`, o que fecha o escopo do contêiner.

Numa Minimal API, o cabeçalho vem da requisição:

```csharp
app.MapPost("/wallet/session", async (HttpRequest request, IBksSessionFactory sessions, CancellationToken ct) =>
{
    var header = new BksRequestHeader(
        request.Headers["X-Device-Id"].ToString(),
        "wallet",
        request.Headers["X-User-Id"].ToString(),
        approverId: null,
        credential: null,
        headers: null);

    var opened = await sessions.OpenAsync(header, ct);
    if (!opened.IsSuccess)
    {
        var errors = opened.Errors.Select(error => new { error.Code, Type = error.Type.ToString(), error.Message });
        return Results.Json(new { Errors = errors }, statusCode: 422);
    }

    await using var session = opened.Value!;
    return Results.NoContent();
});
```

Num Worker, o serviço monta o próprio cabeçalho, com o usuário dele, e abre uma sessão por unidade de
trabalho:

```csharp
public sealed class SettlementWorker(IBksSessionFactory sessions) : BackgroundService
{
    private static readonly BksRequestHeader Header =
        new("settlement-worker", "batch", "svc-settlement", approverId: null, credential: null, headers: null);

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var opened = await sessions.OpenAsync(Header, ct);
            if (opened.IsSuccess)
            {
                await using var session = opened.Value!;
                // a unidade de trabalho usa session.Identity, session.CorrelationId e session.ReferenceDate
            }

            await Task.Delay(TimeSpan.FromMinutes(1), ct);
        }
    }
}
```

As saídas públicas devolvem `BksResult<T>`, com o valor ou a coleção de `BksError`. Falha de validação,
de identidade ou de infraestrutura volta como resultado, não como exceção. Na falha, `Errors` traz o
erro técnico e, em seguida, o reportável com `DefaultFailureCode` e `DefaultFailureMessage`. O que
mostrar ao cliente é decisão do host.

| Código | Quando |
|---|---|
| `40001` | `DeviceId` vazio |
| `70001` | identidade recusada ou de outro tenant |
| `52001` | string de conexão indisponível |
| `52002` | string de conexão recusada pela política do banco |
| `52003` | data de referência indisponível |
| `50001` | falha inesperada numa porta |

A política do PostgreSQL exige SSL (Secure Sockets Layer) na string de conexão, salvo quando todo host
é `localhost` ou `127.0.0.1`.

## Telemetria

A fonte e o medidor do motor se chamam `Bks.Engine`, os dois em `BksDiagnostics`. O motor não cria
provider: o host liga a fonte e o medidor no provider dele. Com o provider ligado, a abertura da sessão
emite o span `bks.session.open`, o filho `bks.session.secret` e o histograma
`bks.session.open.duration`, com o desfecho `Success` ou `Failure`. Cada nome é uma constante de
`BksDiagnostics`. Usuário, dispositivo, aprovador, credencial e segredo não entram em span nem em
métrica.

## As guardas de arquitetura

`dotnet test` roda, junto dos testes do motor, dez guardas que conferem a estrutura:

- cada pasta só usa o que o papel dela permite, e o driver de banco fica no adaptador;
- porta é assíncrona, e a superfície pública fica nas seis áreas, com o prefixo `Bks`;
- só entra pacote aprovado em `docs/canonical/PACOTES.md`, na versão escrita;
- todo tipo público consta de `docs/canonical/VOCABULARIO.md`, e todo membro público consta de
  `tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` e tem documentação XML;
- comentário tem até cinco linhas, sem marca de severidade nem ponteiro para documento;
- tipo interno mora em `Internal/`, e a árvore de testes espelha a de código.

Quem acrescenta tipo, membro público ou pacote atualiza o documento ou a lista na mesma mudança; senão a
guarda reprova.

## Stack

.NET 10 · `Microsoft.Extensions.DependencyInjection.Abstractions` ·
`OpenTelemetry.Api.ProviderBuilderExtensions` · `Npgsql` · xUnit v3 com `Assert` nativo.
