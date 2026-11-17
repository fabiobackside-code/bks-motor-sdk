# Test Spec — Composição e sessão

- **Feature:** marco `F1` — composição e sessão, segunda das seis FEATs (especificações de feature) do
  release 1.0.0
- **Arquivo de feature:** `specs/features/FEAT-composicao-e-sessao.md` (Aprovada em 2026-10-28)
- **Projeto:** bks-motor-sdk
- **Status:** Aprovado em 2026-10-28; cenários 18, 19 e 20 emendados pelo ADR-048 no mesmo dia
- **Criado:** 2026-10-28

---

## 1. Objetivo

Provar que o consumidor compõe o motor sem I/O e abre uma sessão pela cascata de oito passos. Cada
passo que recusa devolve o código dele e o par técnico + reportável, e nada vaza do segredo. A API de
exemplo sobe com os três domínios. Os cenários seguem os critérios de aceite `CA-01` a `CA-29` da
FEAT (especificação de feature), e as bordas vêm das regras dela.

**Convenção dos cenários.** "O contêiner" é um `ServiceCollection` concreto, construído no teste com
`AddBksEngine`. "Opções válidas" são `TenantId = "acme"` e os padrões das outras propriedades. "O
cabeçalho válido" é `DeviceId = "dev-1"`, `Channel = "wallet"` e `UserId = "u-1"`. "O par" é o erro
técnico seguido do `Business` com `DefaultFailureCode` e `DefaultFailureMessage`. "A string local" é
`Host=localhost;Database=bks;Username=bks`. Nenhum teste abre conexão com banco.

## 2. Cenários Principais

### Cenário 1 — Build, pacote e superfície

```gherkin
Given a solution com a FEAT entregue
When  dotnet build, dotnet test e dotnet pack são executados
Then  o build termina com "0 Aviso(s)" e "0 Erro(s)"
And   todos os testes passam, guardas incluídas, sem teste pulado
And   o pack gera um único .nupkg, Bks.Engine
And   a API de exemplo não gera pacote, não tem PackageReference e não aparece em InternalsVisibleTo
```

**Critérios de aceite cobertos:** `CA-01`, `CA-02`.

### Cenário 2 — Documentos normativos e documentação XML

```gherkin
Given a FEAT entregue
When  as guardas de vocabulário, de baseline e de superfície aprovada rodam
Then  todo tipo público da FEAT está no VOCABULARIO.md como "entregue", e IBksAuthorizer e IBksCipher seguem "planejado"
And   Microsoft.Extensions.DependencyInjection.Abstractions, OpenTelemetry.Api.ProviderBuilderExtensions e Npgsql estão no PACOTES.md com versão, para Bks.Engine
And   Microsoft.Extensions.DependencyInjection está no PACOTES.md com versão, para Bks.Engine.Tests
And   todo membro público está na lista aprovada e tem documentação XML
```

**Critérios de aceite cobertos:** `CA-03`, `CA-04`, `CA-05` (documentação).

### Cenário 3 — Composição sem I/O

```gherkin
Given opções válidas, com Secrets vazio
And   nenhum banco no ar
When  AddBksEngine é chamado e o contêiner é construído
Then  IBksSessionFactory é resolvida sem exceção
And   nenhuma conexão de rede é tentada
```

**Critério de aceite coberto:** `CA-06`.

### Cenário 4 — Composição recusada

```gherkin
Given opções com <propriedade> = <valor>
When  AddBksEngine é chamado
Then  BksCompositionException é lançada
And   a mensagem nomeia <propriedade>
```

| propriedade | valor |
|---|---|
| `TenantId` | `""` |
| `TenantId` | `"   "` |
| `ExecutionTimeout` | `TimeSpan.Zero` |
| `ExecutionTimeout` | `TimeSpan.FromSeconds(-1)` |
| `DefaultFailureCode` | `59999` |
| `DefaultFailureCode` | `70000` |
| `Database` | `(BksDatabase)99` |
| `ConnectionSecretName` | `""` |
| `DefaultFailureMessage` | `""` |

```gherkin
Given um IServiceCollection em que AddBksEngine já foi chamado
When  AddBksEngine é chamado de novo
Then  BksCompositionException é lançada
```

**Critérios de aceite cobertos:** `CA-07`, `CA-08`.

### Cenário 5 — Padrões das options e do banco

```gherkin
Given BksEngineOptions criada só com TenantId
Then  Database é BksDatabase.PostgreSql, de valor 0
And   ExecutionTimeout é 5 minutos
And   ConnectionSecretName é "ConnectionString"
And   DefaultFailureCode é 60999 e DefaultFailureMessage é "Transação não concluída"
And   BksDatabase tem um único valor
```

**Critério de aceite coberto:** `CA-09`.

### Cenário 6 — Sem provider de telemetria

```gherkin
Given o contêiner com opções válidas
When  TracerProvider e MeterProvider são pedidos ao contêiner
Then  os dois vêm nulos
```

**Critério de aceite coberto:** `CA-10`.

### Cenário 7 — Sessão aberta pelo host confiável

```gherkin
Given o contêiner com opções válidas e Secrets com "ConnectionString" = a string local
And   o cabeçalho válido, com ApproverId = "sup-1"
When  OpenAsync é chamado
Then  o resultado é sucesso
And   Identity.Subject é "u-1", Identity.Channel é "wallet", Identity.ApproverId é "sup-1"
And   Identity.TenantId é "acme"
And   CorrelationId não é vazio
And   ReferenceDate é nula
```

**Critério de aceite coberto:** `CA-11`.

### Cenário 8 — Cabeçalho inválido

```gherkin
Given o cabeçalho válido com DeviceId = <valor>
And   um resolver de identidade espião
When  OpenAsync é chamado
Then  o resultado é falha com Contract 40001, seguido do par
And   o resolver não foi chamado
```

| valor |
|---|
| `""` |
| `"  "` |
| `null` |

**Critério de aceite coberto:** `CA-12`.

### Cenário 9 — Um código para toda recusa de identidade

```gherkin
Given <situação>
When  OpenAsync é chamado
Then  o resultado é falha com Security 70001, seguido do par
And   o código e a mensagem do erro técnico são iguais nos três casos
```

| situação |
|---|
| o cabeçalho válido sem `UserId`, com o host confiável |
| um resolver do consumidor que devolve falha |
| um resolver do consumidor que devolve identidade com `TenantId = "outro"` |

**Critério de aceite coberto:** `CA-13`.

### Cenário 10 — Segredo de conexão ausente

```gherkin
Given o contêiner com opções válidas e Secrets vazio
When  OpenAsync é chamado com o cabeçalho válido
Then  o resultado é falha com Infrastructure 52001, seguido do par
```

**Critério de aceite coberto:** `CA-14`.

### Cenário 11 — Política de conexão do PostgreSQL

```gherkin
Given Secrets com "ConnectionString" = <string>
When  OpenAsync é chamado com o cabeçalho válido
Then  o resultado é <resultado>
```

| string | resultado |
|---|---|
| `Host=db.example.com;Database=bks;SSL Mode=Disable` | falha, `Infrastructure` `52002` e o par |
| `Host=db.example.com;Database=bks;SSL Mode=Prefer` | falha, `52002` |
| `Host=db.example.com;Database=bks;SSL Mode=Allow` | falha, `52002` |
| `Host=db.example.com;Database=bks` | falha, `52002`: o padrão do driver não é `Require` |
| `Host=localhost;Database=bks;SSL Mode=Disable` | sucesso |
| `Host=127.0.0.1;Database=bks` | sucesso |
| `Host=db.example.com;Database=bks;SSL Mode=Require` | sucesso |
| `Host=db.example.com;Database=bks;SSL Mode=VerifyFull` | sucesso |
| `Database=bks;SSL Mode=Require` | falha, `52002`: sem `Host` |
| `Host=db.example.com;SSL Mode=Require` | falha, `52002`: sem `Database` |
| `isto não é uma string de conexão` | falha, `52002` |

**Critério de aceite coberto:** `CA-15`.

### Cenário 12 — O segredo não vaza

```gherkin
Given Secrets com "ConnectionString" = "Host=db.example.com;Database=bks;Password=s3gr3d0;SSL Mode=Disable"
And   um ActivityListener e um MeterListener ativos
When  OpenAsync é chamado e recusa pela política
Then  nenhuma mensagem de erro, tag de span, evento de span nem atributo de métrica contém "s3gr3d0"
And   nenhum contém a string de conexão inteira
```

```gherkin
Given um BksSecret criado com o valor "s3gr3d0"
Then  ToString() devolve "***"
And   Reveal() devolve "s3gr3d0"
```

**Critério de aceite coberto:** `CA-16`.

### Cenário 13 — Data de referência

```gherkin
Given um provedor de data registrado com AddBksReferenceDateProvider<T>(), que devolve 2026-10-28
When  OpenAsync é chamado com o cabeçalho válido
Then  ReferenceDate é 2026-10-28
And   o provedor recebeu a identidade resolvida
```

```gherkin
Given um provedor de data que devolve falha
When  OpenAsync é chamado
Then  o resultado é falha com Infrastructure 52003, seguido do par
```

**Critério de aceite coberto:** `CA-17` (o caso sem provedor está no cenário 7).

### Cenário 14 — Falha inesperada numa porta

```gherkin
Given <porta> trocada por um adaptador que lança InvalidOperationException
When  OpenAsync é chamado com o cabeçalho válido
Then  o resultado é falha com Infrastructure 50001, seguido do par
And   a exceção não escapa
```

| porta |
|---|
| `IBksIdentityResolver` |
| `IBksSecretProvider` |
| `IBksReferenceDateProvider` |

```gherkin
Given IBksIdentityResolver trocada por um adaptador que lança OperationCanceledException
When  OpenAsync é chamado
Then  OperationCanceledException propaga
```

**Critério de aceite coberto:** `CA-18`.

### Cenário 15 — Mensagem e código padrão trocados

```gherkin
Given opções com DefaultFailureCode = 61000 e DefaultFailureMessage = "Operação indisponível"
And   Secrets vazio
When  OpenAsync é chamado com o cabeçalho válido
Then  o segundo erro da coleção é Business 61000 "Operação indisponível"
```

**Critério de aceite coberto:** `CA-19`.

### Cenário 16 — Porta do consumidor com dependência Scoped

```gherkin
Given um resolver do consumidor registrado com AddBksIdentityResolver<T>(ServiceLifetime.Scoped), que recebe uma dependência Scoped
When  duas sessões são abertas
Then  cada sessão recebeu uma instância diferente da dependência
And   dentro de uma sessão, a instância é a mesma
```

**Critério de aceite coberto:** `CA-20`.

### Cenário 17 — Descarte do escopo

```gherkin
Given uma dependência Scoped que implementa IAsyncDisposable e marca quando é descartada
When  a sessão é aberta e descartada com await using
Then  a dependência foi descartada
```

```gherkin
Given a mesma dependência, e Secrets vazio
When  OpenAsync recusa com 52001
Then  a dependência foi descartada antes de o resultado voltar
```

**Critério de aceite coberto:** `CA-21`.

### Cenário 18 — Spans da sessão

```gherkin
Given um ActivityListener sobre a fonte "Bks.Engine"
When  uma sessão é aberta com sucesso, com Channel = "wallet"
Then  existe o span "bks.session.open" com a tag bks.channel = "wallet"
And   existe o span "bks.session.secret", filho de "bks.session.open"
```

```gherkin
Given o mesmo ouvinte, e Secrets vazio
When  OpenAsync recusa com 52001
Then  "bks.session.open" termina com status Error
And   cada erro da falha é um evento "bks.error" no span, com error.type, bks.error.code e bks.error.source
```

```gherkin
Given nenhum ouvinte sobre a fonte "Bks.Engine"
When  uma sessão é aberta
Then  nenhuma Activity é criada pela fonte
```

**Critérios de aceite cobertos:** `CA-22`, `CA-23`.

### Cenário 19 — Métrica da sessão

```gherkin
Given um MeterListener sobre o medidor "Bks.Engine"
When  uma abertura bem-sucedida e uma recusada por 70001 acontecem
Then  "bks.session.open.duration" tem duas medições, em segundos
And   a bem-sucedida tem bks.channel, bks.outcome = "Success" e não tem error.type
And   a recusada tem bks.channel, bks.outcome = "Failure" e error.type = "Security"
And   nenhum atributo tem o valor de UserId, DeviceId ou ApproverId
```

**Critério de aceite coberto:** `CA-24`.

### Cenário 20 — API de exemplo

```gherkin
Given a string local em user-secrets da API de exemplo
When  a API sobe e o .http é executado
Then  POST /wallet/session, /gym/session e /clinic/session com X-User-Id e X-Device-Id devolvem 204
And   sem X-User-Id devolvem 422, com 70001 e 60999 na coleção
And   sem X-Device-Id devolvem 422, com 40001 e 60999 na coleção
And   nenhuma resposta traz a fonte do erro
```

**Critérios de aceite cobertos:** `CA-25`, `CA-26`. Teste manual, pelo `.http`; a API de exemplo não tem
teste automatizado.

### Cenário 21 — Documentação

```gherkin
Given a FEAT entregue
When  app/dotnet/README.md, o README da API de exemplo e app/dotnet/ARCHITECTURE.md são lidos
Then  o README de app/dotnet/ separa motor e exemplo e mostra a composição e a abertura em Minimal API e em Worker
And   o README da API de exemplo traz o PostgreSQL local, a string por user-secrets ou Bks__Secrets__ConnectionString, como subir e o que cada chamada do .http exercita
And   o ARCHITECTURE traz a cascata salto a salto, os códigos 40001, 50001, 52001, 52002, 52003 e 70001 e a razão das options prontas
And   os README não contêm "ADR-", "FEAT-", "TEST-", "TASK-" nem "CA-"
And   o writing_guard passa nos três arquivos
```

**Critérios de aceite cobertos:** `CA-27`, `CA-28`, `CA-29`.

## 3. Cenários de Borda

| # | Situação | Entrada / Condição | Resultado esperado | Tipo |
|---|----------|-------------------|-------------------|------|
| `E1` | Ordem da cascata (regra 9) | `DeviceId` vazio e `Secrets` vazio | só `40001`: o primeiro passo que recusa encerra | Validação |
| `E2` | Ordem da cascata (regra 9) | `UserId` ausente e `Secrets` vazio | só `70001`; a porta de segredo não é chamada | Validação |
| `E3` | Troca de porta depois do padrão (regra 6) | `AddBksEngine` e depois `AddBksSecretProvider<T>()` | o adaptador do consumidor é o usado; o repositório em memória não é chamado | Validação |
| `E4` | Segredo por outro nome (regra 18) | `ConnectionSecretName = "Pg"` e `Secrets` com `"Pg"` = a string local | sucesso | Validação |
| `E5` | `Secrets` com outro nome só (regra 18) | `Secrets` com `"Outro"` e o nome padrão ausente | `52001` | Validação |
| `E6` | `GetSecretAsync` por nome (regra 17) | `Secrets` com `"ApiKey"` = `"k"` | `GetSecretAsync("ApiKey")` devolve sucesso com `Reveal()` = `"k"`; nome ausente devolve `52001` | Validação |
| `E7` | Canal ausente (regra 8) | o cabeçalho válido com `Channel = null` | sucesso; `Identity.Channel` nulo; o span e a métrica levam `bks.channel` vazio, sem exceção | Limite |
| `E8` | `Credential` e `Headers` com o host confiável (regra 15) | o cabeçalho válido com `Credential = "token"` e `Headers` preenchido | sucesso; nada da credencial aparece em span nem em atributo | Segurança |
| `E9` | Host em maiúsculas (regra 20) | `Host=LOCALHOST;Database=bks;SSL Mode=Disable` | sucesso | Limite |
| `E10` | Lista de hosts (regra 20) | `Host=localhost,db.example.com;Database=bks;SSL Mode=Disable` | `52002`: a exceção local vale só quando todo host é local | Segurança |
| `E11` | Descarte duplo (regra 7) | `DisposeAsync` chamado duas vezes | nenhuma exceção; a dependência é descartada uma vez | Resiliência |
| `E12` | Cancelamento antes de abrir (regra 12) | `CancellationToken` já cancelado | `OperationCanceledException` propaga; o escopo, se aberto, é descartado | Resiliência |
| `E13` | Data com sessão recusada (regra 9) | provedor de data registrado e `Secrets` vazio | `52001`; o provedor de data não é chamado | Validação |
| `E14` | Origem do erro (regra 13) | qualquer recusa da cascata | `Source` preenchido; a origem não aparece na mensagem dos erros | Validação |
| `E15` | Composição sem host (regra 4) | `AddBksEngine` num `ServiceCollection` puro, sem `IHost` | o contêiner é construído e a sessão abre | Limite |

As bordas `E10` e `E12` fixam comportamento que a FEAT deixa implícito: a exceção local vale para o host
local, e a lista de hosts com um remoto não é local; o cancelamento segue a regra 12. As duas foram
confirmadas na aprovação deste `TEST`, em 2026-10-28.

## 4. Cenários Fora de Escopo

| Caso | Motivo para não testar aqui |
|------|-----------------------------|
| Conexão com o PostgreSQL, runner e `spt` | FEAT de transação |
| Autorização por transação e cifra | FEAT de transação |
| As nove transações da API de exemplo e o SQL de domínio | FEAT de transação |
| `AddBksEngineTelemetry`, exportação e a lista completa de nomes | FEAT de telemetria |
| Integração por Testcontainers | não há I/O nesta FEAT |
| Status HTTP como contrato do motor | a política de exposição é do consumidor; o exemplo só a mostra |

## 5. Pré-condições de Ambiente

- SDK do .NET 10; `dotnet --version` começa com `10.`.
- A FEAT das guardas concluída, com as dez guardas verdes.
- Versões dos pacotes da FEAT aprovadas e escritas em `PACOTES.md` **antes** de entrar no `.csproj`.
- Para o cenário 20, um PostgreSQL local qualquer, com a string em user-secrets; a sessão não conecta,
  então basta a string válida.
- Sem rede, sem contêiner nos testes automatizados.

## 6. Rastreabilidade

- **Feature:** `specs/features/FEAT-composicao-e-sessao.md` — `CA-01` a `CA-29`, origem dos cenários 1
  a 21; regras 1 a 29, origem das bordas `E1` a `E15`.
- **PRD (documento de requisitos do produto):** `docs/canonical/PRD-bks-motor-sdk.md` (v10) — `R1`, `R2`, `R4` a `R8`, `R10`, `R11`, `R13`,
  `R14`, `R16`, `R75`, `R79`, `R95`, `R100`, `R103`; `RN4`, `RN6` a `RN9`, `RN13`, `RN17`, `RN22` a
  `RN24`, `RN26`, `RN28`, `RN40`.
- **Contexto:** `docs/canonical/CONTEXT.md` (v14) — § Sessão e configuração, § Portas outbound,
  § Segurança, § Telemetria, § A API de exemplo.
