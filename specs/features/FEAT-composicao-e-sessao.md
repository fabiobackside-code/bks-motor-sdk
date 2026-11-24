---
relacionada: [ADR-048, ADR-001, ADR-017, ADR-018, ADR-020, ADR-021, ADR-023, ADR-025, ADR-031, ADR-033, ADR-035, ADR-037, ADR-038, ADR-039, ADR-041, ADR-046, ADR-047]
---
# FEAT-composicao-e-sessao

- **Bounded Context:** Composição e sessão do motor — da configuração do host até a sessão aberta
- **Status:** Concluída em 2026-10-28 (TASKs 029 a 039), com o alinhamento do ADR-048 nas TASKs 040 a
  042; 189 testes
- **Projeto:** bks-motor-sdk
- **Marco do PRD (documento de requisitos do produto):** `F1`, segunda FEAT (especificação de
  feature) do recorte: guardas → composição e sessão → esquema SQL → transação → telemetria → publicação
- **Baseado em:** `docs/canonical/PRD-bks-motor-sdk.md` (v10), `docs/canonical/CONTEXT.md` (v13)
- **Padrão de implementação:** `[TXC]` na abertura da sessão, uma cascata de passos com estado;
  `[ALT-4]` UtilityScript na composição, que só registra serviços
- **Depende de:** a FEAT das guardas concluída, com a marca de ajuste sobre o papel de cache
- **Criado:** 2026-10-28

---

## Ajustes depois da entrega

Confrontada com o motor NQuantic 3.x, a entrega foi ajustada pelo ADR-048:

- `BksRequestHeader` tem construtor explícito e propriedades `init`, no lugar do record posicional. A
  documentação dos seis parâmetros passaria do teto de cinco linhas de comentário. A superfície é a
  mesma.
- `BksResult<T>` não tem `IsReplay`: o replay devolve o resultado original e aparece na telemetria.
- Os nomes de span, de instrumento e de atributo são constantes públicas de `BksDiagnostics`. O evento
  de erro usa `error.type`, e o desfecho da métrica é `Success` ou `Failure` (TASK-040).
- A abertura da sessão usa `IServiceScopeFactory` direto, em `Internal/Session/` (TASK-041).
- A API de exemplo devolve `422` em toda recusa, com a coleção de erros (TASK-042).

## Objetivo

O consumidor compõe o motor a partir da configuração do host e abre uma sessão por unidade de
trabalho. A sessão sai com a identidade resolvida, a string de conexão obtida pela porta de segredo e
conferida pela política do banco, e a data de referência, quando houver provedor. Nada disso faz I/O
na subida.

A FEAT também cria a API de exemplo com os três domínios de uso — carteira, academia e clínica —, ainda
só com a composição e a abertura de sessão. As transações de cada domínio entram na FEAT de transação.

Cobre do PRD:

- comportamento: `R1`, `R2`, `R4` a `R8`, `R10`, `R11`, `R13`, `R14`, `R16`, `R75`, `R79`, `R103`;
- na parte da sessão: `R95`, `R100`, `RN17`;
- forma .NET: `RN4`, `RN6` a `RN9`, `RN13`, `RN22` a `RN24`, `RN26`, `RN28`, `RN40`.

## Regras de negócio

O motor não tem regra de negócio própria. As regras abaixo são do contrato da composição e da sessão.

### Composição

1. **A composição recebe as options prontas**: `AddBksEngine(BksEngineOptions options)`. O consumidor
   as liga do `IConfiguration` com `GetSection("Bks").Get<BksEngineOptions>()`, que é do host.
   `BksEngineOptions` é `record` com `init`, e um `Action<T>` não atribui propriedade `init`: a forma
   cede, a imutabilidade fica (`NF23`).
2. **As options** (`RN6`):

   | Propriedade | Tipo | Padrão | Regra |
   |---|---|---|---|
   | `TenantId` | `string`, `required` | — | não vazio |
   | `Database` | `BksDatabase` | `PostgreSql` | valor definido no enum |
   | `ExecutionTimeout` | `TimeSpan` | 5 minutos | maior que zero |
   | `ConnectionSecretName` | `string` | `"ConnectionString"` | não vazio |
   | `Secrets` | `IReadOnlyDictionary<string, string>` | vazio | — |
   | `DefaultFailureMessage` | `string` | `"Transação não concluída"` | não vazio |
   | `DefaultFailureCode` | `int` | `60999` | entre 60000 e 69999 |

   Não há `ConnectionString`, `SessionScope`, `UserId` nem modo de idempotência.
3. **`AddBksEngine` valida as options na hora e recusa com `BksCompositionException`**, nomeando a
   propriedade. Também recusa a segunda chamada no mesmo `IServiceCollection`. A exceção é erro de
   programação e nunca vira resultado (`R14`).
4. **A composição não faz I/O** (`R4`). Ela registra serviços e declara a fonte de spans e o medidor
   pelo registro do OpenTelemetry, sem criar provider (`RN24`).
5. **A chave `Database` escolhe a implementação interna** daquele banco: na 1.0.0, só a política de
   conexão do PostgreSQL nesta FEAT. A leitura do catálogo, o runner e o armazenamento da chave entram
   pela FEAT da 4a (`R103`).
6. **As portas têm adaptador padrão e troca explícita.** `AddBksEngine` registra os padrões. O
   consumidor troca com `AddBksIdentityResolver<T>()`, `AddBksSecretProvider<T>()` e
   `AddBksReferenceDateProvider<T>()`, encadeados nele. Cada um substitui o registro anterior e aceita
   o tempo de vida que o consumidor declarar, `Scoped` inclusive.

### Sessão

7. **Uma sessão por unidade de trabalho**: `IBksSessionFactory.OpenAsync(BksRequestHeader header,
   CancellationToken ct)` devolve `BksResult<IBksSession>`. `IBksSession` é `IAsyncDisposable`, usada
   com `await using`. O descarte fecha o escopo do contêiner, e, a partir da FEAT de transação, a
   conexão (`R2`, `RN7`).
8. **O cabeçalho**, `BksRequestHeader`, é `readonly record struct` em `Bks.Engine.Sessions`:

   ```csharp
   public readonly record struct BksRequestHeader(
       string DeviceId,
       string? Channel,
       string? UserId,
       string? ApproverId,
       string? Credential,
       IReadOnlyDictionary<string, string>? Headers);
   ```

   O construtor não valida: falha de validação volta como resultado, nunca como exceção. A chave de
   idempotência não está no cabeçalho, porque é da transação (`R6`).
9. **A abertura é uma cascata, e o primeiro passo que recusa encerra:**

   | # | Passo | Recusa com |
   |---|---|---|
   | 1 | confere o cabeçalho: `DeviceId` não vazio | `Contract`, `40001` |
   | 2 | abre o escopo do contêiner | — |
   | 3 | resolve a identidade pela porta | `Security`, `70001` |
   | 4 | confere que o tenant da identidade é o das options | `Security`, `70001` |
   | 5 | pede a string de conexão pela porta de segredo | `Infrastructure`, `52001` |
   | 6 | aplica a política de conexão do banco da chave | `Infrastructure`, `52002` |
   | 7 | resolve a data de referência, se houver provedor | `Infrastructure`, `52003` |
   | 8 | gera o `CorrelationId` da sessão | — |

   Em qualquer recusa, o escopo é descartado antes de responder.
10. **Um código por capacidade** (`R79`, `NF8`). Usuário ausente, credencial recusada e tenant divergente
    devolvem o mesmo `70001`. O motivo real vai só ao span, sem valor sensível.
11. **O par técnico + reportável vale em toda falha da abertura** (`R75`). A coleção traz o erro técnico
    e o `Business` padrão, com `DefaultFailureCode` e `DefaultFailureMessage` das options.
12. **Falha inesperada não chega crua** (`R95`). Exceção lançada por uma porta vira `Infrastructure`,
    `50001`, com o par. `OperationCanceledException` propaga.
13. **A origem do erro** é preenchida por `CallerMemberName` e `CallerFilePath`, vai ao span e nunca ao
    cliente (`R77`, `RN22`).

### Identidade

14. **A porta de identidade**, `IBksIdentityResolver`, recebe o cabeçalho e devolve
    `BksResult<BksIdentity>`. `BksIdentity` é `record` com construtor público (`RN13`):
    `Subject`, `TenantId`, `Channel?`, `ApproverId?`, `Roles`, `Scopes` e `Claims`. O `UserId` da sessão
    é o `Subject`.
15. **O padrão é o host confiável** (`R10`). Ele aceita o que o host já resolveu: `Subject` igual a
    `UserId`, `Channel` e `ApproverId` do cabeçalho, `TenantId` das options, papéis e escopos vazios.
    Sem `UserId` no cabeçalho, recusa com `70001`. A `Credential` e os `Headers` ficam para um resolver
    do consumidor ou para a futura API-ACL.
16. **O Worker monta o próprio cabeçalho**, com o `UserId` do serviço, e abre uma sessão por unidade de
    trabalho (`RN28`).

### Segredo e política de conexão

17. **A string de conexão vem só da porta de segredo** (`R11`). `IBksSecretProvider` tem
    `GetSecretAsync(string name, CancellationToken ct)` e `GetConnectionStringAsync(CancellationToken
    ct)`, ambos devolvendo `BksResult<BksSecret>`.
18. **O padrão é o repositório em memória**, preenchido na composição com `Secrets`. A string de
    conexão é o segredo de nome `ConnectionSecretName`. Segredo ausente recusa na abertura, com `52001`:
    a composição não sabe se o consumidor trocará a porta depois.
19. **`BksSecret` não revela o valor**: `ToString()` devolve `***`, e o valor sai só por `Reveal()`.
    Nenhuma mensagem de erro, span ou atributo carrega o valor.
20. **A política de conexão é a do banco da chave** (`R16`). A do PostgreSQL, interna em
    `Internal/Database/PostgreSql/`, lê a string com o `NpgsqlConnectionStringBuilder`:
    - string que não se lê, ou sem `Host` ou `Database`: recusa;
    - `SSL Mode` `Disable`, `Allow` ou `Prefer`: recusa, salvo com `Host` `localhost` ou `127.0.0.1`;
    - `Require`, `VerifyCA` ou `VerifyFull`: aceita.

    O SSL (Secure Sockets Layer) é exigido porque o Supabase o exige, e o PostgreSQL local do
    desenvolvedor não o tem.

### Data de referência

21. **A data de referência é resolvida uma vez, na abertura da sessão** (`R5`).
    `IBksReferenceDateProvider.GetReferenceDateAsync(BksIdentity identity, CancellationToken ct)`
    devolve `BksResult<DateOnly>`. Sem provedor registrado, a data fica nula. Todas as transações da
    sessão usam a mesma data.

### Telemetria da sessão

22. **A sessão nasce instrumentada** (`R100`, `RN23`). O motor tem um `ActivitySource` e um `Meter`, os
    dois de nome `Bks.Engine`, expostos em `Bks.Engine.Diagnostics`:

    | Nome | Tipo | Atributos |
    |---|---|---|
    | `bks.session.open` | span, a abertura inteira | `bks.channel` |
    | `bks.session.secret` | span, filho, a ida à porta de segredo | — |
    | `bks.session.open.duration` | histograma, segundos | `bks.channel`, `bks.outcome`, `error.type` |

    Falha marca o span em erro e registra cada erro como evento `bks.error`, com `error.type`,
    `bks.error.code` e `bks.error.source`. O desfecho da métrica é `Success` ou `Failure`. Sem ouvinte,
    nenhum span é criado. Os nomes são constantes públicas de `BksDiagnostics`; a FEAT de telemetria
    completa a lista [ADR-048].
23. **Atributo de métrica é de conjunto fechado** (`R91`). Usuário, dispositivo e aprovador não entram
    em atributo nenhum.

### API de exemplo

24. **`app/dotnet/samples/Bks.Engine.Sample.Api`** nasce nesta FEAT (`RN40`): Minimal API na solution,
    só para teste manual, com `IsPackable` falso, sem `PackageReference` e sem `InternalsVisibleTo`.
25. **Três domínios, três grupos de rota**, cada um com o seu canal:

    | Grupo | Canal | Transações, na FEAT de transação |
    |---|---|---|
    | `/wallet` | `wallet` | validar senha, consultar saldo, transferir entre contas |
    | `/gym` | `gym` | cadastrar aluno, consultar o treino do dia, anotar feedback |
    | `/clinic` | `clinic` | agendar consulta, consultar a agenda de um médico ou de todos, cadastrar médico |

    Nesta FEAT cada grupo tem só `POST /{grupo}/session`, que abre a sessão e devolve `204` ou a falha. A
    rota sai quando entrar a primeira transação do grupo.
26. **O host monta o cabeçalho** a partir de `X-User-Id`, `X-Device-Id` e `X-Approver-Id`, com o canal do
    grupo. A identidade segue com o host confiável.
27. **Toda recusa sai `422`, com a coleção de erros**: código, natureza e mensagem, na ordem do motor.
    A fonte vai só ao log. É o exemplo da política de exposição que o motor não decide [ADR-048].
28. **A string de conexão não entra no repositório**: vem de `dotnet user-secrets` ou da variável
    `Bks__Secrets__ConnectionString`. O `appsettings.json` versionado traz só `TenantId` e
    `ConnectionSecretName`.
29. **O repositório separa motor e exemplo.** O `README.md` de `app/dotnet/` diz o que é o pacote e o que
    é exemplo. O `README.md` da API de exemplo traz o roteiro de ambiente: o PostgreSQL local, a
    string de conexão, como subir a API e o que cada chamada do `.http` exercita.

## Entidades e Value Objects

| Tipo | Namespace | Forma | Papel |
|---|---|---|---|
| `BksEngineOptions` | `Bks.Engine.Hosting` | `sealed record` | configuração estática |
| `BksDatabase` | `Bks.Engine.Hosting` | `enum`, `PostgreSql = 0` | chave do banco |
| `BksCompositionException` | `Bks.Engine.Hosting` | `sealed class : Exception` | composição recusada |
| `BksEngineServiceCollectionExtensions` | `Bks.Engine.Hosting` | `static class` | `AddBksEngine` e as trocas de porta |
| `BksDiagnostics` | `Bks.Engine.Diagnostics` | `static class` | nomes da fonte, do medidor, dos spans e dos atributos |
| `IBksSession` | `Bks.Engine.Sessions` | `interface : IAsyncDisposable` | sessão; nesta FEAT, `Identity`, `CorrelationId` e `ReferenceDate` |
| `IBksSessionFactory` | `Bks.Engine.Sessions` | `interface` | `OpenAsync` |
| `BksRequestHeader` | `Bks.Engine.Sessions` | `readonly record struct` | o que o host entrega para abrir a sessão |
| `BksIdentity` | `Bks.Engine.Sessions` | `sealed record` | identidade resolvida |
| `BksResult<T>` | `Bks.Engine.Sessions.Results` | `sealed record` | `IsSuccess`, `Value`, `Errors`, `Error`; sem `IsReplay` [ADR-048] |
| `BksError` | `Bks.Engine.Sessions.Results` | `sealed record` | `Type`, `Origin`, `Code`, `Message`, `Source` |
| `BksErrorType` | `Bks.Engine.Sessions.Results` | `enum` | `Contract`, `Infrastructure`, `Business`, `Security` |
| `BksErrorOrigin` | `Bks.Engine.Sessions.Results` | `enum` | `Engine`, `SqlRuntime`, `SqlTransaction`, `SqlBusiness`, `Network` |
| `IBksIdentityResolver` | `Bks.Engine.Extensibility` | `interface` | porta de identidade |
| `IBksSecretProvider` | `Bks.Engine.Extensibility` | `interface` | porta de segredo |
| `BksSecret` | `Bks.Engine.Extensibility` | `sealed class` | segredo que não se revela no texto |
| `IBksReferenceDateProvider` | `Bks.Engine.Extensibility` | `interface` | porta de data de referência |

Tipos internos: a fábrica de sessão, a sessão, o contexto da abertura (o TXC (contexto da transação)
na forma de sessão), o host confiável, o repositório de segredo em memória e a política de conexão do
PostgreSQL. Ficam em `Internal/Session/` e em `Internal/Database/PostgreSql/`.

**Mudanças no `VOCABULARIO.md`**, na mesma entrega: entram `BksRequestHeader`,
`BksEngineServiceCollectionExtensions`, `BksDiagnostics`, `IBksSecretProvider` e `BksSecret`; os
tipos da tabela acima passam a `entregue`. `IBksAuthorizer` e `IBksCipher` seguem `planejado`: recebem
o contexto da transação e entram na FEAT de transação.

**Mudanças no `PACOTES.md`**, com aprovação do autor antes do `.csproj`:

| Projeto | Pacote | Uso |
|---|---|---|
| `Bks.Engine` | `Microsoft.Extensions.DependencyInjection.Abstractions` | registro, em `Hosting/` |
| `Bks.Engine` | `OpenTelemetry.Api.ProviderBuilderExtensions` 1.19.1 | declarar fonte e medidor, em `Hosting/` |
| `Bks.Engine` | `Npgsql` | `NpgsqlConnectionStringBuilder`, na política, em `Internal/Database/PostgreSql/` |
| `Bks.Engine.Tests` | `Microsoft.Extensions.DependencyInjection` | contêiner concreto nos testes |

`Microsoft.Extensions.Options` segue aprovado e fora do `.csproj`: as options são registradas como
instância, sem `IOptions<T>`.

## Operações (use cases) e Pipeline (Minimal)

| Operação | Entrada | Saída | Pipeline |
|---|---|---|---|
| compor o motor | `BksEngineOptions` | serviços registrados, ou `BksCompositionException` | nenhum: registro |
| trocar uma porta | o tipo do adaptador | serviços registrados | nenhum: registro |
| abrir a sessão | `BksRequestHeader` | `BksResult<IBksSession>` | Minimal: a cascata da regra 9 |
| descartar a sessão | — | escopo descartado | — |

Não há etapa `[10]` a `[50]` nesta FEAT: o pipeline de transação entra na FEAT de transação.

```
OpenAsync(header)
  └── span bks.session.open
        1 cabeçalho        → Contract 40001
        2 escopo
        3 identidade       → IBksIdentityResolver         → Security 70001
        4 tenant           → options.TenantId             → Security 70001
        5 segredo          → span bks.session.secret
                             IBksSecretProvider           → Infrastructure 52001
        6 política         → interna, do banco da chave   → Infrastructure 52002
        7 data             → IBksReferenceDateProvider?   → Infrastructure 52003
        8 CorrelationId
  ← BksResult<IBksSession>    (falha: técnico + reportável; escopo descartado)
```

## Integrações (TCP frames / filas / SEDA (estágios guiados por eventos))

Nenhuma. A composição e a sessão não falam com rede, fila nem banco. A porta de segredo do consumidor
pode ir a um cofre; esse I/O é do adaptador dele, e o span `bks.session.secret` o mede. A conexão com o
PostgreSQL abre na primeira chamada de `spt`, na FEAT de transação.

## Fora de escopo

| O que | Onde entra |
|---|---|
| registro tipado de transação, fábrica do envelope, executor e etapas | FEAT de transação |
| `IBksAuthorizer` e `IBksCipher`, que recebem o contexto da transação | FEAT de transação |
| as nove transações dos três domínios, as `spt` e as tabelas de domínio da API de exemplo | FEAT de transação, com o SQL de domínio em `samples/Bks.Engine.Sample.Api/sql/` |
| DDL do motor, `spx`, `fcn` e template | FEAT de esquema SQL |
| conexão com o banco e runner | FEAT de transação |
| `AddBksEngineTelemetry` e a lista completa de nomes | FEAT de telemetria |
| contêiner do PostgreSQL no repositório | fora: a API de exemplo não tem contêiner, e o banco local é do desenvolvedor |
| adaptador de cofre, validação de token | fora do motor |

## Critérios de aceite (verificáveis — viram goals do LOOP-4)

Cada critério tem um teste em `tests/Bks.Engine.Tests/`, na pasta que espelha a de `src/`.

**Build e superfície**

- [x] CA-01 — `dotnet build` limpo, sem warning; `dotnet test` verde, com as guardas.
- [x] CA-02 — `dotnet pack` gera um pacote, `Bks.Engine`; a API de exemplo não gera pacote, não tem
      `PackageReference` e não aparece em `InternalsVisibleTo`.
- [x] CA-03 — Todo tipo da tabela de entidades está no `VOCABULARIO.md` como `entregue`, e a guarda de
      vocabulário passa.
- [x] CA-04 — Os pacotes novos estão no `PACOTES.md` com versão, e a guarda de baseline passa.
- [x] CA-05 — Todo membro público tem documentação XML; nenhum método do motor passa de 30 linhas.

**Composição**

- [x] CA-06 — Com options válidas, `Secrets` vazio e nenhum banco no ar, o contêiner é construído e
      `IBksSessionFactory` é resolvida sem exceção e sem I/O.
- [x] CA-07 — `AddBksEngine` lança `BksCompositionException` nomeando a propriedade em cada caso:
      `TenantId` vazio; `ExecutionTimeout` zero ou negativo; `DefaultFailureCode` fora de 60000–69999;
      `Database` fora do enum; `ConnectionSecretName` vazio; `DefaultFailureMessage` vazio.
- [x] CA-08 — A segunda chamada de `AddBksEngine` no mesmo `IServiceCollection` lança
      `BksCompositionException`.
- [x] CA-09 — O padrão de `Database` é `BksDatabase.PostgreSql`, de valor zero, e o enum tem um valor.
- [x] CA-10 — Depois de `AddBksEngine`, nenhum `TracerProvider` nem `MeterProvider` é resolvível.

**Sessão**

- [x] CA-11 — Com o host confiável, `OpenAsync` devolve sucesso; `Identity.Subject`, `Channel` e
      `ApproverId` são os do cabeçalho, e `Identity.TenantId` é o das options.
- [x] CA-12 — `DeviceId` vazio devolve `Contract` `40001` mais o `Business` padrão, sem chamar a porta
      de identidade.
- [x] CA-13 — Cabeçalho sem `UserId`, resolver que recusa e tenant divergente devolvem o mesmo código,
      `Security` `70001`, mais o `Business` padrão.
- [x] CA-14 — Segredo de conexão ausente devolve `Infrastructure` `52001` mais o `Business` padrão.
- [x] CA-15 — Política: `SSL Mode=Disable` com `Host=db.example.com` recusa com `52002`; a mesma
      string com `Host=localhost` abre; `SSL Mode=Require` abre; string que não se lê recusa com `52002`.
- [x] CA-16 — Nenhuma mensagem de erro, span ou atributo contém o valor do segredo;
      `BksSecret.ToString()` devolve `***`.
- [x] CA-17 — Sem provedor de data, `ReferenceDate` é nula; com provedor, é a data dele; provedor que
      falha devolve `Infrastructure` `52003` mais o `Business` padrão.
- [x] CA-18 — Porta que lança `InvalidOperationException` devolve `Infrastructure` `50001` mais o
      `Business` padrão; porta que lança `OperationCanceledException` faz a exceção propagar.
- [x] CA-19 — `DefaultFailureCode` e `DefaultFailureMessage` trocados nas options aparecem no erro
      reportável.
- [x] CA-20 — Um resolver do consumidor registrado com `AddBksIdentityResolver<T>()` e dependência
      `Scoped` recebe uma instância por sessão; duas sessões recebem instâncias diferentes.
- [x] CA-21 — `DisposeAsync` descarta o escopo: uma dependência `Scoped` `IAsyncDisposable` é
      descartada. Numa abertura que falha, o escopo também é descartado.

**Telemetria**

- [x] CA-22 — Com `ActivityListener`, uma abertura bem-sucedida emite `bks.session.open`, com
      `bks.channel`, e o filho `bks.session.secret`; uma que falha marca o span em erro.
- [x] CA-23 — Sem ouvinte, nenhuma `Activity` é criada.
- [x] CA-24 — Com `MeterListener`, `bks.session.open.duration` registra uma medição por abertura, com
      `bks.channel`, `bks.outcome` (`Success` ou `Failure`) e `error.type`; nenhum atributo leva usuário,
      dispositivo ou aprovador.

**API de exemplo e documentação**

- [x] CA-25 — A API de exemplo compila na solution e sobe com a string de conexão por user-secrets.
- [x] CA-26 — O `.http` traz, por domínio, a sessão aberta, a identidade recusada sem `X-User-Id` e o
      cabeçalho inválido sem `X-Device-Id`; a falha sai com o status da regra 27.
- [x] CA-27 — O `README.md` de `app/dotnet/` separa motor e exemplo e mostra a composição e a abertura
      da sessão em Minimal API e em Worker; o README da API de exemplo traz o roteiro de ambiente.
- [x] CA-28 — O `ARCHITECTURE.md` traz a cascata da abertura salto a salto, os códigos de erro da
      sessão e a razão de `AddBksEngine` receber as options prontas.
- [x] CA-29 — O README do componente não cita ADR nem código de spec; o `writing_guard` passa nos dois
      README e no `ARCHITECTURE.md`.
