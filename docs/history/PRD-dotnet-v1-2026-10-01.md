---
projeto: bks-motor-sdk
plataforma: dotnet
version: 1
baseado_em: docs/canonical/PRD-bks-motor-sdk.md (v3)
status: rascunho
atualizado: 2026-09-10
---

# PRD .NET — bks-motor-sdk

**Status:** Rascunho
**Versão:** 1
**Plataforma:** .NET / C#
**Ordem de execução:** **primeira** — esta plataforma sai antes da Go, por fatia [ADR-008]

> **Este documento é derivado.** O que o motor faz está em `PRD-bks-motor-sdk.md`; aqui está **como a
> plataforma .NET o expressa**.
>
> Cada requisito declara o **pai** no PRD comum e a marca:
>
> | Marca | Significado |
> |---|---|
> | **adotado** | o requisito comum se realiza sem ajuste de forma; a plataforma não acrescenta nada |
> | **ajustado** | a plataforma expressa o comportamento de forma própria, por exigência de idioma |
>
> Requisito sem pai é sinal de que o PRD comum está incompleto (NF20). A tabela de **§4 Ajustes** é o
> inventário da divergência desta plataforma.

---

## 1. Identidade da plataforma

| # | Requisito | Pai | Marca |
|---|---|---|---|
| RN1 | Alvo único `net10.0`. **Sem multi-targeting** e sem compatibilidade com framework anterior — o projeto é green field, sem versão publicada a manter. A solution é `.slnx`. | — (restrição de plataforma; CLAUDE.md) | — |
| RN2 | Namespace raiz `Bks.Engine`. Três pacotes: `Bks.Engine` (Core, sem driver), `Bks.Engine.SqlServer`, `Bks.Engine.PostgreSql`. O nome do repositório não entra no contrato público. | R7, R32 | adotado |
| RN3 | Todo tipo público leva prefixo `Bks`. | NF3 | adotado |
| RN4 | O Core referencia apenas `System.*` — sem Dapper, sem driver, sem `Microsoft.Extensions.*`, sem framework web. | NF2 | ajustado — a regra comum é "não depende de framework, driver ou transporte"; em .NET isso se verifica como `System.*` apenas |

## 2. Tipos e contratos

| # | Requisito | Pai | Marca |
|---|---|---|---|
| RN5 | A configuração estática é `BksEngineOptions`, um `record` com seis propriedades `init`: `ConnectionString`, `TenantId`, `SessionScope`, `ExecutionTimeout`, `UserId?` e a mensagem/código padrão de falha. | R1 | ajustado — `record` com `required` e `init` |
| RN6 | A sessão por requisição é `BksSession`; o escopo é `BksSessionScope.Scoped` (default) ou `Singleton`, registrado no `IServiceCollection`. | R2 | ajustado — escopo expresso pelo ciclo de vida do contêiner de DI |
| RN7 | O resultado é `BksResult<T>`, carregando `IReadOnlyList<BksError> Errors`, o indicador de sucesso e a marca de replay. `Error` sobrevive como o primeiro da lista. O chamador testa `if (!result.IsSuccess)`. | R31 | ajustado — **Result Pattern explícito.** Ver §4 e o contraste com Go |
| RN8 | `BksError` é `record (BksErrorType Type, BksErrorOrigin Origin, int Code, string Message, string Source)`. Sem campo de exposição. | R30 | ajustado — `record` posicional |
| RN9 | `BksErrorType` e `BksErrorOrigin` são `enum`. | R30 | ajustado |
| RN10 | `BksAction` é `[Flags] enum` com quatro valores: `Validate=1`, `Execute=2`, `Confirm=4`, `Cancel=8`. O bit `16` **não existe no enum** e é ligado pelo motor ao montar `@pAction`. | R12, R12a | ajustado — `[Flags]` dá a combinação por bitmask nativamente |
| RN11 | O estado da transação é `BksStatus`, um `enum` com os oito valores; nunca `string`. | R15 | ajustado |
| RN12 | O estado devolvido pela recuperação é `BksTransactionState`, um `record` com `AllowedActions` como `IReadOnlyList<BksAction>` e `Steps` como `IReadOnlyList<BksTransactionStep>`. | R33, R34, R35 | ajustado — `IReadOnlyList` para coleção somente leitura |
| RN13 | Objetos imutáveis são `record`, nunca `class`. | — (CLAUDE.md) | — |
| RN14 | Tipagem forte é mandatória: sem `dynamic`, sem `object` sem justificativa explícita. | — (CLAUDE.md) | — |

## 3. Infraestrutura e ciclo de vida

| # | Requisito | Pai | Marca |
|---|---|---|---|
| RN15 | A porta de execução de procedure é `IBksProcedureExecutor`, declarada no Core. A implementação usa **Dapper** e vive no pacote do dialeto. | R7, R32 | ajustado — Dapper como biblioteca de acesso |
| RN16 | A porta de data de referência é `IBksReferenceDateProvider`, opcional. A de leitura de journal é `IBksJournalReader`, **interna ao adapter**. | R32 | adotado |
| RN17 | A configuração vem de `IConfiguration`, **restrita à camada Infrastructure**. O Core não a referencia. | R1, NF8 | ajustado — `IConfiguration` é a abstração de configuração da plataforma |
| RN18 | A telemetria usa `ActivitySource` e `Activity`. O tipo base de step abre o span, mede, captura erro e fecha. | R39, R42 | ajustado — `ActivitySource` / OpenTelemetry .NET |
| RN19 | Cancelamento e prazo trafegam por `CancellationToken` em toda operação assíncrona. Métodos assíncronos têm sufixo `Async`. | — (CLAUDE.md, convenção) | — |
| RN20 | O ciclo de vida em host de worker usa `IHostedService`. | R3 | ajustado |
| RN21 | A recusa de escopo "único no processo" sem identidade acontece na **validação de registro no contêiner**, na subida — não em runtime. | R3 | ajustado — o ponto de recusa é o registro no `IServiceCollection` |

## 4. Ajustes — o inventário da divergência

Esta é a tabela que o dicionário de vocabulário cobra (NF16). Cada linha é um ponto em que a
plataforma .NET expressa o comportamento de forma própria, **com a justificativa de idioma**.

| Requisito comum | Forma .NET | Por que não é neutro |
|---|---|---|
| R31 — resultado carrega coleção de erros | `BksResult<T>` com `Errors` | o Result Pattern é idiomático em C#; o alternativo (`out` + `bool`) é pior na plataforma. **Em Go a forma é `(T, error)`** — ver `PRD-bks-motor-sdk-go.md` RG7 |
| R30 — erro com dois eixos | `record` posicional com cinco campos | `record` dá imutabilidade e igualdade estrutural sem código |
| R12 — quatro actions por bitmask | `[Flags] enum` | a plataforma tem suporte nativo a bitmask tipada |
| R1 — seis parâmetros de configuração | `record` com `required` e `init` | `required` faz o compilador cobrar o obrigatório |
| R2 — escopo de sessão configurável | ciclo de vida do `IServiceCollection` | o contêiner de DI da plataforma já é o mecanismo de escopo |
| R3 — recusa na inicialização | validação no registro do contêiner | é onde a plataforma tem o ponto de falha rápida |
| NF2 — núcleo sem dependência externa | `System.*` apenas | a verificação na plataforma é por `using` e referência de assembly |
| R7, R32 — porta de execução | `IBksProcedureExecutor` + Dapper no adapter | interface no Core, implementação na Infrastructure |
| R39, R42 — telemetria | `ActivitySource` / `Activity` | é a API de tracing da plataforma |
| R1 — timeout | `TimeSpan` com default de 5 minutos | tipo de duração da plataforma |

## 5. Testes e guardas

| # | Requisito | Pai | Marca |
|---|---|---|---|
| RN22 | Testes unitários em **xUnit com `Assert` nativo**. **Proibido FluentAssertions** — a v8 passou a licença comercial paga. | — (CLAUDE.md) | — |
| RN23 | Testes de integração com **Testcontainers**. | — (CLAUDE.md) | — |
| RN24 | Projeto de teste único dentro de `src/`, conforme a convenção do repositório. | — (CLAUDE.md) | — |
| RN25 | A suíte de guardas lê a **coluna .NET** do dicionário de vocabulário e confronta com os tipos públicos dos três pacotes por reflexão. | NF17, NF19 | ajustado — reflexão de assembly |
| RN26 | Guardas da F1: pureza do Core (recusa `using` de biblioteca externa ou driver), idioma (recusa identificador público em português), orçamento de comentário (teto de 5 linhas por bloco, sem marca de severidade). | NF18 | ajustado — as guardas inspecionam código-fonte C# e assemblies |
| RN27 | Cada guarda tem os três testes de NF18: não há violação; a guarda detecta violação plantada; a guarda aceita o legítimo. | NF18 | adotado |

## 6. Critérios de aceite próprios

Acrescentam aos de §10 do PRD comum, **não os substituem**.

- [ ] `dotnet build` limpo, sem warning novo, nos três projetos.
- [ ] `dotnet test` verde, com xUnit e `Assert` nativo; nenhuma referência a FluentAssertions em
      qualquer `.csproj`.
- [ ] `<TargetFramework>net10.0</TargetFramework>` nos três `.csproj`; a solution é `.slnx`.
- [ ] A guarda de pureza recusa uma referência a Dapper plantada em `Bks.Engine`.
- [ ] A guarda de idioma recusa um identificador público em português plantado.
- [ ] A guarda de vocabulário falha quando um tipo público novo não está na coluna .NET do dicionário.
- [ ] `BksAction` não tem valor `16`: a combinação "transicionadora sem registro" **não é expressável
      no tipo**.
- [ ] `BksEngineOptions` com `SessionScope = Singleton` e `UserId` nulo falha no registro do
      contêiner, não na primeira chamada.
- [ ] `README.md` e `ARCHITECTURE.md` presentes e atualizados (NF13).

## 7. Questões em aberto desta plataforma

Nenhuma bloqueia a `F1 .NET`.

- [ ] **QN1 — Nome do tipo base de step.** `BksStep`? `BksBaseStep`? E que funções além de telemetria
      ele oferece. Corresponde a Q11 do PRD comum; bloqueia a F4. [CONTEXT §Lacunas 7]
- [ ] **QN2 — Projeto de teste único ou projeto separado de arquitetura** para as guardas.
      Corresponde a Q8 do PRD comum.

## 8. Fontes

- `docs/canonical/PRD-bks-motor-sdk.md` (v3) — o PRD comum, pai de todo requisito aqui
- `docs/canonical/CONTEXT.md` (v3) — §As duas plataformas, para a regra de paridade
- `decisions/ADR-008.md` — a decisão de duas plataformas e a ordem de construção
- `CLAUDE.md` do repositório e o perfil global — RN1, RN13, RN14, RN19, RN22, RN23, RN24
- `docs/canonical/PRD-bks-motor-sdk-go.md` — a plataforma par; consultar ao registrar divergência
