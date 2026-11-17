---
projeto: bks-motor-sdk
plataforma: dotnet
version: 4
baseado_em: docs/canonical/PRD-bks-motor-sdk.md (v6)
status: rascunho
atualizado: 2026-10-08
---

# PRD .NET — bks-motor-sdk

**Status:** Rascunho
**Versão:** 4
**Plataforma:** .NET / C#
**Ordem de execução:** **primeira** — esta plataforma sai antes da Go, por fatia [ADR-008]

> **Este documento é derivado.** O que o motor faz está em `PRD-bks-motor-sdk.md`; aqui está **como a
> plataforma .NET o expressa**.
>
> Cada requisito declara o **pai** no PRD comum e a marca:
>
> | Marca | Significado |
> |---|---|
> | **adotado** | o requisito comum se realiza sem ajuste de forma |
> | **ajustado** | a plataforma expressa o comportamento de forma própria, por exigência de idioma |
>
> Requisito sem pai é sinal de que o PRD comum está incompleto (NF22). A tabela de **§4 Ajustes** é o
> inventário da divergência desta plataforma.
>
> **O que mudou desde a v3:** o registro aceita tipo ou fábrica, resolvido a cada execução (RN16, pai
> R101); o executor-template ganha `OnConfirmedAsync` e `OnCancelledAsync` (RN20, pai R102); a `[50]`
> crítica é síncrona com estorno automático, e a não crítica é fire-and-forget (RN35, pai R94); a
> exceção do efeito não muda o resultado (RN36). Tudo do PRD comum v6. A v3 está em
> `docs/history/PRD-dotnet-v3-2026-10-08.md`.
>
> **O que mudou da v2 para a v3:** entram a `[50]` crítica no registro (RN35) e a exceção capturada (RN36),
> pais R94 e R95 do PRD comum v5; os spans internos (R100) entram no RN23. A v2 está em
> `docs/history/PRD-dotnet-v2-2026-10-07.md`.
>
> **O que mudou da v1 para a v2:** os pais foram renumerados com o PRD comum v4; entram pacotes por
> dialeto PostgreSQL, os seis namespaces, segurança, registro por código, catálogo, contrato,
> executor-template, simulação, métricas e composição da telemetria. A v1 está em
> `docs/history/PRD-dotnet-v1-2026-10-01.md`.

---

## 1. Identidade da plataforma

| # | Requisito | Pai | Marca |
|---|---|---|---|
| RN1 | Alvo único `net10.0`, sem multi-targeting. A solution é `.slnx`. | — (restrição de plataforma; CLAUDE.md) | — |
| RN2 | Pacotes: `Bks.Engine` (núcleo, sem driver) e `Bks.Engine.PostgreSql`. `Bks.Engine.Auth.Http` entra quando a API-ACL existir; `Bks.Engine.SqlServer` fica para quando o dialeto entrar. | R24, R21 | adotado |
| RN3 | O núcleo tem seis namespaces públicos, na ordem do consumidor: `Bks.Engine.Hosting`, `.Diagnostics`, `.Sessions`, `.Sessions.Results`, `.Sessions.Transactions`, `.Extensibility`. O resto fica em `Bks.Engine.Internal.*`, com visibilidade `internal`. A raiz não tem código, e a pasta é o namespace. | NF5 | ajustado — namespace e `internal` são o mecanismo de superfície da plataforma [ADR-018] |
| RN4 | Todo tipo público leva prefixo `Bks`. | NF3 | adotado |
| RN5 | **Pureza por papel** [ADR-022]: o código em `Bks.Engine.Internal.*` referencia só `System.*` e `JsonSchema.Net`, mais a API de tracing e métricas de `System.Diagnostics`. O SDK do OpenTelemetry, o exportador OTLP e as abstrações de hospedagem só são referenciados em `Bks.Engine.Hosting`. | NF1, NF2 | ajustado — em .NET a fronteira é verificada por namespace, porque núcleo e composição dividem o assembly |

## 2. Tipos e contratos

| # | Requisito | Pai | Marca |
|---|---|---|---|
| RN6 | A configuração estática é `BksEngineOptions`, `record` com `TenantId` (`required`), `SessionScope`, `ExecutionTimeout`, `UserId?`, a mensagem/código padrão de falha e os segredos a registrar. **Sem `ConnectionString`.** | R1 | ajustado — `record` com `required` e `init` |
| RN7 | A sessão é `BksSession`; o escopo é `BksSessionScope.Scoped` (default) ou `Singleton`, registrado no `IServiceCollection`. | R2 | ajustado — escopo pelo ciclo de vida do contêiner |
| RN8 | O resultado é `BksResult<T>`, com `IReadOnlyList<BksError> Errors`, o indicador de sucesso e a marca de replay. `Error` é o primeiro da lista. | R72 | ajustado — Result Pattern explícito; ver §4 |
| RN9 | `BksError` é `record (BksErrorType Type, BksErrorOrigin Origin, int Code, string Message, string Source)`. `BksErrorType` tem `Contract`, `Infrastructure`, `Business` e `Security`. | R70, R71 | ajustado — `record` posicional e `enum` |
| RN10 | `BksAction` é `[Flags] enum` com `Validate = 1`, `Execute = 2`, `Confirm = 4`, `Cancel = 8`. O bit `16` não existe no enum. | R38 | ajustado — `[Flags]` dá bitmask tipada |
| RN11 | O estado é `BksStatus`, `enum` com os oito valores. | R42 | ajustado |
| RN12 | O estado devolvido pela recuperação é um `record` com `AllowedActions` e `Steps` como `IReadOnlyList<>` e o cabeçalho da execução. | R80–R82 | ajustado — `IReadOnlyList` para coleção somente leitura |
| RN13 | `BksIdentity` tem construtor público: um adaptador externo a constrói. | R13 | adotado |
| RN14 | O TXC é `record` passado por parâmetro. **Sem `AsyncLocal`.** | R7 | ajustado |
| RN15 | Objetos imutáveis são `record`. Sem `dynamic` e sem `object` sem justificativa. | — (CLAUDE.md) | — |

## 3. Infraestrutura e ciclo de vida

| # | Requisito | Pai | Marca |
|---|---|---|---|
| RN16 | O registro é `AddBksEngine` no `IServiceCollection`, e cada transação é registrada por código com `AddTransaction<TIn, TEnvelope, TOut>(code, …)`. O mapeador, o executor e as etapas entram **por tipo**, resolvidos pelo contêiner, ou **por fábrica** `Func<IServiceProvider, T>`. O motor os resolve **a cada execução**, num escopo próprio, respeitando o tempo de vida registrado; porta `Scoped` é admitida. | R17, R101 | ajustado — o contêiner de DI é o ponto de composição da plataforma [ADR-028] |
| RN17 | As portas ficam em `Bks.Engine.Extensibility`: runner, `IIdentityResolver`, `IAuthorizer`, segredo, `ICipher` e data de referência. A leitura de journal e de log é interna ao adapter. | R21, R8–R12, R5 | ajustado — interfaces num namespace de extensão |
| RN18 | O runner padrão vive em `Bks.Engine.PostgreSql`, sobre **Dapper e `Npgsql`**, com `CALL` e parâmetros ligados por nome. | R21, R25, R27 | ajustado — Dapper sobre `Npgsql` [ADR-002, ADR-015] |
| RN19 | A conferência de contrato usa `JsonSchema.Net`, no draft 2020-12. | R20 | ajustado [ADR-014] |
| RN20 | O executor-template é **classe base abstrata** com métodos a sobrescrever. A confirmação e o cancelamento são do motor e não se sobrescrevem; o efeito do consumidor vai em `OnConfirmedAsync` e `OnCancelledAsync`, chamados depois da ação. | R22, R102 | ajustado — herança é idioma da plataforma [ADR-029] |
| RN21 | A base de etapa é `BksStep<TSubject>`, com `Order`, `AllowedActions`, `ExecuteCoreAsync` e o span `step.{Order}`. | R32, R35 | ajustado [ADR-018] |
| RN22 | A origem do erro é preenchida por `CallerMemberName` e `CallerFilePath`. | R77 | ajustado |
| RN23 | Tracing por `ActivitySource`, e métricas por `System.Diagnostics.Metrics`. `Bks.Engine.Diagnostics` expõe o nome da fonte, do medidor e dos instrumentos. | R87, R90, R100 | ajustado — API de tracing e métrica da biblioteca base |
| RN24 | `AddBksEngine` declara a fonte e o medidor pelo registro do OpenTelemetry, sem criar provider. `AddBksEngineTelemetry`, encadeado nele, compõe a telemetria com `ServiceName`, `Tracing` e `Metrics` acrescentados pelo cliente. | R88, R89 | ajustado [ADR-020] |
| RN25 | Pacotes do OpenTelemetry no `Bks.Engine`: `OpenTelemetry.Api.ProviderBuilderExtensions`, `OpenTelemetry.Extensions.Hosting` e `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `1.19.1`. As instrumentações de HTTP e SQL são do cliente. | R89, NF11 | ajustado [ADR-020] |
| RN26 | Configuração do host por `IConfiguration`; o domínio recebe valor primitivo e não referencia `Microsoft.Extensions.*`. | R1, NF6 | ajustado [ADR-001] |
| RN27 | `CancellationToken` em toda operação assíncrona; sufixo `Async`. | — (convenção) | — |
| RN28 | Worker usa `IHostedService`. A recusa do `Singleton` sem `UserId` acontece na validação de registro do contêiner, na subida. | R3 | ajustado |
| RN35 | A `[50]` crítica é declarada no `AddTransaction`, junto da etapa, e é aguardada antes da resposta. A não crítica roda fora da chamada, sem ser aguardada. A crítica registrada com execução desacoplada falha na validação de registro do contêiner, na subida. | R94 | ajustado — a composição da plataforma é o contêiner, como no RN16 e no RN28 [ADR-030] |
| RN36 | Exceção lançada por etapa, mapeador ou decisor é capturada pelo motor e vira `BksError` de `Infrastructure`. `OperationCanceledException` propaga. Exceção — `OperationCanceledException` inclusive — lançada por `OnConfirmedAsync` ou `OnCancelledAsync` vai ao span e não muda o resultado. | R95, R102 | ajustado — exceção é o mecanismo de falha inesperada da plataforma [ADR-029] |

## 4. Ajustes — o inventário da divergência

| Requisito comum | Forma .NET | Por que não é neutro |
|---|---|---|
| R72 — coleção de erros | `BksResult<T>` com `Errors` | Result Pattern é idiomático em C#. **Em Go é `(T, error)`** — ver o PRD Go, RG7 |
| R70 — erro com dois eixos | `record` posicional e `enum` | imutabilidade e igualdade estrutural sem código |
| R38 — actions por bitmask | `[Flags] enum` | bitmask tipada nativa |
| R1 — configuração | `record` com `required` | o compilador cobra o obrigatório |
| R2, R3 — escopo e recusa | ciclo de vida e validação do `IServiceCollection` | o contêiner é o mecanismo de escopo e o ponto de falha rápida |
| R17, R101 — registro por código e dependência da aplicação | `AddTransaction<…>` no DI, por tipo ou fábrica, resolvido a cada execução | a composição da plataforma é o contêiner |
| R22, R102 — executor-template e efeito posterior | classe base abstrata, com `OnConfirmedAsync`/`OnCancelledAsync` | herança é idioma; em Go é interface mais função |
| R7 — contexto por parâmetro | `record` | — |
| R77 — origem do erro | atributos de chamador | o compilador preenche |
| NF2 — fronteira API × SDK | por namespace (`Hosting`) | núcleo e composição dividem o assembly; em Go a fronteira é o subpacote |
| R87–R90 — telemetria | `ActivitySource`, `Meter` e `AddBksEngineTelemetry` | API de diagnóstico da biblioteca base e composição no contêiner |
| NF10 — timeout | `TimeSpan`, default 5 minutos | tipo de duração da plataforma |

## 5. Testes e guardas

| # | Requisito | Pai | Marca |
|---|---|---|---|
| RN29 | xUnit com `Assert` nativo. **Proibido FluentAssertions.** | — (CLAUDE.md) | — |
| RN30 | Integração com Testcontainers sobre PostgreSQL. | — (CLAUDE.md) | — |
| RN31 | As sete guardas ficam na pasta `Architecture/` do projeto de teste e entram na F1. | NF17 | ajustado — inspecionam assemblies por reflexão e código-fonte C# |
| RN32 | A guarda de vocabulário lê a coluna .NET do dicionário e confronta com os tipos públicos por reflexão. | NF16, NF19 | ajustado |
| RN33 | A guarda de orçamento de comentário recusa bloco acima de 5 linhas, marca de severidade, ponteiro para documento e código de spec. | NF20 | adotado [ADR-021] |
| RN34 | Cada guarda tem os três testes de NF18. | NF18 | adotado |

## 6. Critérios de aceite próprios

Acrescentam aos de §10 do PRD comum, **não os substituem**.

- [ ] `dotnet build` limpo, sem warning novo; `dotnet test` verde, com xUnit e `Assert` nativo.
- [ ] `net10.0` em todos os `.csproj`; a solution é `.slnx`.
- [ ] Nenhum arquivo de código na raiz do `Bks.Engine`; nenhum tipo de `Internal` público.
- [ ] A guarda de pureza recusa uma referência ao SDK do OpenTelemetry plantada fora de
      `Bks.Engine.Hosting`, e uma referência a Dapper plantada no `Bks.Engine`.
- [ ] A guarda de baseline recusa um pacote fora da lista aprovada.
- [ ] `BksAction` não tem valor `16`.
- [ ] `BksEngineOptions` não tem `ConnectionString`; com `Singleton` e `UserId` nulo, falha no registro.
- [ ] Sem `AddBksEngineTelemetry`, nenhum `TracerProvider` nem `MeterProvider` é criado.
- [ ] Uma etapa que lança `InvalidOperationException` produz `BksResult` com falha de `Infrastructure`;
      com `OperationCanceledException`, a exceção propaga.
- [ ] `OnConfirmedAsync` que lança devolve `BksResult` de sucesso, e a exceção aparece no span.
- [ ] Um executor com dependência `Scoped` no construtor é registrado por tipo e resolvido numa
      execução, sem `IServiceProvider` capturado na composição.
- [ ] `README.md` e `ARCHITECTURE.md` presentes e atualizados; o README sem ADR nem código de spec.

## 7. Questões em aberto desta plataforma

- [ ] **QN1 — Referência direta às abstrações de `Microsoft.Extensions.*`.** O `AddBksEngine` vive em
      `Bks.Engine.Hosting` e precisa de `IServiceCollection`. Essas abstrações chegam de forma
      transitiva pelos pacotes do OpenTelemetry aprovados, mas não estão na lista de pacotes do
      ADR-014/015/020 como referência direta. **Confirmar antes da F1 .NET.**

As questões da v1 fecharam: o nome da base de etapa (`BksStep<TSubject>`) e o lugar das guardas
(`Architecture/` no projeto de teste), ambos no ADR-018.

## 8. Fontes

- `docs/canonical/PRD-bks-motor-sdk.md` (v6) — o PRD comum, pai de todo requisito aqui
- `docs/canonical/CONTEXT.md` (v9) — §As duas plataformas, §Superfície pública, §Telemetria
- `decisions/ADR-001`, `002`, `008`, `014`, `015`, `018`, `020` a `030`
- `CLAUDE.md` do repositório e o perfil global — RN1, RN15, RN27, RN29, RN30
- `docs/canonical/PRD-bks-motor-sdk-go.md` (v4) — a plataforma par
