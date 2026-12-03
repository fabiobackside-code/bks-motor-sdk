# STATUS (estado do projeto) — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-12-03, T-13 em curso: TASKs 118 a 124 e 129 concluídas; 784 testes, 42
> vermelhos previstos da TASK-124
---

## Em uma frase

**O motor conduz a transação inteira no PostgreSQL, com compensação e reenvio; a 4c-1, executar agora e
decidir depois, está especificada e em implementação.** A FEAT `FEAT-pendente-decisao` foi aprovada em
2026-12-03 e saiu em 12 TASKs, 118 a 129. As duas primeiras já criaram a superfície: `BksPendingKey`,
`BksRecordedExecution`, os modos `Pending`, `ConfirmPending` e `CancelPending`, a sobrecarga
`Envelope(create, rehydrate)` e os códigos `40011` e `60700` a `60705`. O SQL da 4c-1 está
pronto, pelas TASKs 120 e 121, e o modo pendente funciona, pelas TASKs 122 e 123: `ExecutePendingAsync`
executa, para antes do `Confirm` e deixa a chave aguardando decisão. O NSU do log passou a se chamar
`TransactionSeqLogId` em toda a API e entrou no contexto, pelo ADR-061 e a TASK-129. As decisões têm os
testes vermelhos escritos, pela TASK-124, e ainda não existem.

---

## Fase atual

**T-13 em curso: LOOP da 4c-1. TASKs 118 a 124 e 129 concluídas; build com `0 Aviso(s) · 0 Erro(s)` e
`total: 784 · falhou: 42`, os 42 vermelhos previstos das decisões. Próxima: a TASK-125, a decisão.**

| TASK | Entrega | Testes ao fim |
|---|---|---|
| 118 | testes de forma da superfície do pendente, por reflexão; sete constantes no teste de códigos; 18 linhas na lista aprovada | 726 · 17 previstas |
| 119 | os tipos, os modos, a sobrecarga e as constantes; `VOCABULARIO.md` | 726 · 0 |
| 120 | testes do SQL: chave em 4 com `raw_data`, recuperação com `p_info_confirm` e `p_info_cancel`, recusa `60701` na etapa 1 do template e das duas `spt` de exemplo | 734 · 9 previstas |
| 121 | a chave grava `raw_data` em 4; a recuperação apagada e criada com as saídas novas; a recusa `60701` no template e nas duas `spt` de exemplo; README do SQL | 734 · 0 |
| 122 | testes do modo pendente, chamando a rota por reflexão; o teste da chave aguardando reescrito; a decisão do cenário 4, o caso b do 6 e o `E4` foram para a TASK-124 | 741 · 8 previstas |
| 123 | a rota `ExecutePendingAsync`; o modo no núcleo; `40011`; a parada depois do `Execute`; a chave em 4 pela porta nova `AwaitDecisionAsync`; o reenvio da chave em 4 | 741 · 0 |
| 129 | `TransactionId` vira `TransactionSeqLogId` no C#, na lista aprovada e na documentação; `BksTransactionContext.TransactionSeqLogId`, nulo na execução (ADR-061) | 741 · 0 |
| 124 | 43 testes: decisões, reidratação e saltos das rotas novas, as decisões chamadas por reflexão; o caminho do `ExecutePendingAsync` já verde | 784 · 42 previstas |
| 125 a 128 | decisão, exemplo, documentação e validação | pendentes |

| Peça | Estado |
|---|---|
| CONTEXT | **v25**, rascunho, de 2026-12-03, com a 4b; defasado pela FEAT da 4c-1, que só entra no canônico depois de entregue |
| Plano de fechamento | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md`; T-00 a T-11 concluídas, T-12 feita para a 4c-1, T-13 em curso. A tabela do plano ainda marca T-08 a T-11 como pendentes |
| PRD (documento de requisitos do produto) | **v14**, rascunho, de 2026-12-01, sobre o CONTEXT v22 |
| FEATs das guardas, composição, esquema SQL, 4a e reenvio e cache | **concluídas**: TASKs 001 a 117 |
| FEAT 4c-1, pendente e decisão | **aprovada em 2026-12-03**, com o TEST; índice em `specs/tasks/INDEX-pendente-decisao.md` |
| FEAT 4c-2 | a especificar depois da 4c-1: recuperação pública, estorno e linha de log sem chave |
| FEATs 4d, telemetria, publicação e documentação | a especificar |

---

## O que trava

O autor pediu para concluir o motor antes de qualquer acerto de consistência de documentação. Os
desalinhamentos conhecidos ficam registrados aqui, sem trabalho: o `CLAUDE.md` aponta para
`outputs/ARCH-bks-motor-sdk.md`, que não existe, e a tabela do plano está atrasada.

### Canônico defasado

O CONTEXT v25 é mais antigo que a FEAT e o TEST da 4c-1, as TASKs 118 a 129 e o ADR-061. Quem destrava é
o `/bks:canonize`, depois da entrega da 4c-1.

### Parecer de manutenibilidade: as três aplicações em Atenção

O `/bks:maintainability` de 2026-12-01, sobre o `23d1ffc`, deu `bks-engine` 58,5,
`bks-engine-sample-api` 65,0 e `bks-sql` 64,5, os três na faixa Atenção. O backlog aprovado,
`outputs/maintainability/backlog-1.0.0.md`, põe cada ação numa classe. A coluna "antes da 4b" entrou na
emenda da 4a, e as ações `C11` e `C13`, na FEAT de reenvio e cache. Quem confirma as projeções é a
avaliação final, a T-21.

### Fora do repositório, com o autor

- **`prj-bks-kit`:** o merge de `feat/repertorio-bks` e `feat/txc-motor` na `main` e o push; o eval
  `claude plugin eval . --case 'dotnet-*'` roda pelo terminal do autor.
- **Limpeza:** apagar `X:\pip-tmp2\claude-eval-scH8Wl` e
  `prj-bks-kit\evals\results\2026-12-01T13-23-29-496Z`.
- **`bks-harness`:** o commit `24dafd9` está em `dev-v1`, na versão 3.1.0; o push é do autor.
- **NQuantic:** o `app/dotnet/nq-sdk/ARCHITECTURE.md` corrigido ficou sem commit, ao lado de mudanças do
  autor no `STATUS.md` e no `JOURNAL.md` dele.
- **claude.ai:** a cópia sincronizada da `bks-dotnet-solutions` foi movida para
  `X:/Claude/skills-archive/2026-12-01/synced/`; volta se continuar nas configurações do claude.ai.

### Docker para a suíte SQL

Os testes de `Sql/`, do adaptador e de ponta a ponta sobem `postgres:18-alpine` pelo Testcontainers. Sem o
Docker Desktop no ar, eles caem com `DockerUnavailableException`, e o G2 do LOOP-4 não tem como ser
verificado. O Docker Desktop não sobe sozinho com o Windows.

### Hooks do kit

- O `dod_docs.py` procura README e ARCHITECTURE pelo nome no `git status --porcelain`, e uma pasta inteira
  fora do git aparece como uma linha só. A correção no kit é `git status --porcelain -uall`.
- O guarda de escrita recusa tipo público novo enquanto o README e o ARCHITECTURE não forem tocados na
  mesma entrega; documente antes de criar o arquivo.
- O guarda de segredo recusa comando de shell que contém um ponto seguido de `Key` ou `key`, como o nome
  do atributo de span da chave, porque lê isso como arquivo de chave. Passe código assim por script num
  arquivo.

### Harvest pendente

O projeto tem ADR ou caso mais novo que o último `/bkhar:harvest`, de 2026-11-17. Não bloqueia nada.

## Próximo passo

1. **T-13:** `/bks:loop` da TASK-125 em diante, até a TASK-128. Docker Desktop no ar antes. A TASK-125
   herda da 124 o nome do campo no `60700`, o dublê da leitura do log no `PipelineTestKit` e a correção da
   corrida confirmar e cancelar na etapa 1 do `Cancel` da `bks.spx_log_transaction`.
2. **T-12 da 4c-2:** `/bks:spec` da recuperação pública, do estorno e da linha de log sem chave.
3. **T-14 e T-15:** 4d e telemetria; depois revisão, refatoração e publicação (T-16 a T-18).

## Decisões desta sessão

| Decisão | Onde ficou |
|---|---|
| O NSU do log se chama `TransactionSeqLogId` em toda a superfície e entra no contexto só na decisão, vindo de quem decide (autor) | ADR-061; FEAT, regra 20; TASK-129 |
| A 4c sai em duas FEATs: 4c-1, pendente e decisão; 4c-2, recuperação, estorno e linha sem chave (autor) | FEAT, cabeçalho e fora de escopo |
| Códigos `40011` para pendente sem log e `60700` a `60705` para as recusas de decisão (autor) | FEAT, tabela de erros; `BksErrorCodes` |
| O pendente roda sem idempotência quando o catálogo não a declara (autor) | FEAT, regra 5 |
| Cancelar a confirmada e confirmar a estornada recusam com `60701` (autor) | FEAT, regra 17 |
| O cancelamento pedido usa a causa `60705` e devolve sucesso com a saída (autor) | FEAT, regras 26 e 27 |
| A falha da decisão não compensa; a transação segue pendente (autor) | FEAT, regra 28 |
| A chave "aguardando decisão" passa a devolver a saída gravada no reenvio, como manda o ADR-042 | FEAT, regras 8 e 9 |
| A etapa 1 da `spt` que não acha a linha recusa com `60701`, para a decisão concorrente | FEAT, regra 31 |
| O estorno entra no motor e na API de exemplo, na 4c-2 (autor) | FEAT, fora de escopo |

## O que o motor é, em resumo

Componente reusável que padroniza fluxo transacional em APIs e serviços sobre banco relacional —
**PostgreSQL primeiro** —, falando com o banco **só por stored procedure**. **O motor conduz a
transação, a aplicação ou a `spt` decide o negócio, conforme o código, e a `spt` faz o ACID.** A régua da construção é a do NQuantic
3.0.0: um desenvolvedor pleno deduz onde cada coisa está.

| Peça | Como ficou |
|---|---|
| Plataforma | **.NET 10 só**; um assembly e um pacote, `Bks.Engine` [ADR-033, ADR-034] |
| Banco | **PostgreSQL / Supabase** por padrão, conexão direta, escolhido por chave nas options [ADR-015, ADR-035] |
| Entregável | pacote no GitLab Package Registry **mais** scripts SQL em artefato da mesma release [ADR-045] |
| Antes do pipeline | identidade na sessão e autorização por transação [ADR-017, ADR-038] |
| Pipeline | `[10]` validação pura · `[20]` idempotência, ligada no catálogo · `[40]` executor · `[50]` crítica ou não, pelos `ADR-039`, `ADR-040`, `ADR-043`, `ADR-030` e `ADR-054` |
| Executor | uma base só, `Validate`, regra, `Execute` e `Confirm`, ou `Cancel` na falha; o catálogo diz se a regra é da aplicação ou da `spt`; o efeito depois da `spt` não muda o resultado, pelos `ADR-039`, `ADR-029` e `ADR-054` |
| Modos | completo, avaliação, pendente com decisão posterior [ADR-039, ADR-042] |
| Actions | `Validate` · `Execute` · `Confirm` · `Cancel` — bitmask; `Register` interno, ligado pela coluna `writes_log` do catálogo, pelos `ADR-007` e `ADR-054` |
| Quem decide | quem executou, com o mesmo cabeçalho; a decisão repetida devolve o desfecho [ADR-019] |
| Registro | `bks.business_log`, fonte de verdade do desfecho, mais a chave e a trilha; sem journal [ADR-016, ADR-049] |
| Compensação | disparada pela base do executor; como compensar é da `spt` e do executor [ADR-039] |
| Erro | dois eixos, coleção, reportável em toda saída pública [ADR-009, ADR-023] |
| Telemetria | Semantic Conventions, `bks.tenant.id` no recurso, composta pelo motor a pedido do cliente [ADR-020, ADR-039] |

---

## Decisões fechadas

| ADR | O que fecha |
|---|---|
| ADR-001 | sessão, options, prefixo `Bks` — **parcialmente superseded pelos ADR-017 e 039** |
| ADR-002 | procedure-only, contrato fixo de `spt` — **parcialmente superseded pelos ADR-014, 015 e 033** |
| ADR-003 | etapas, idempotência, actions, máquina de estados, journal — **parcialmente superseded pelos ADR-005, 007, 014, 016, 019 e 043; ajustado pelos ADR-039, 040 e 051** |
| ADR-004 | modelos sem de-para, envelope, replay, NSU — **parcialmente superseded pelos ADR-009 e 015** |
| ADR-005 | escopo transacional no SQL — **parcialmente superseded pelo ADR-039** (quem chama o `Cancel`) |
| ADR-006 | envelope com `data` único |
| ADR-007 | `Register` implícito — **ajustado pelo ADR-050** |
| ADR-008 | duas plataformas — **substituído pelo ADR-034** |
| ADR-009 | erro — **parcialmente superseded pelo ADR-017; ajustado pelos ADR-055 e 056; completado pelo ADR-059** |
| ADR-010 | log em dois campos — **parcialmente superseded pelo ADR-016** |
| ADR-011 | o cliente encadeia — **superseded pelo ADR-039** |
| ADR-012 | três documentos — **substituído pelo ADR-034** |
| ADR-013 | detalhe de linguagem contra regra — **ajustado pelo ADR-022** |
| ADR-014 | segunda colheita — **parcialmente superseded pelos ADR-020, 039, 040, 042, 043 e 044** |
| ADR-015 | PostgreSQL e o layout da `spt` |
| ADR-016 | log como fonte de verdade — **parcialmente superseded pelo ADR-019; completado pelo ADR-060** |
| ADR-017 | segurança dentro do motor — **ajustado pelo ADR-038** |
| ADR-018 | namespaces e guardas — **parcialmente superseded pelos ADR-020, 034 e 044** |
| ADR-019 | quem decide, decisão repetida |
| ADR-020 | telemetria composta — **ajustado pelo ADR-022** |
| ADR-021 | comentário sem ponteiro; README sem SDD |
| ADR-022 | fronteira API × SDK do OpenTelemetry por papel |
| ADR-023 | reportável em toda saída; exceção tipada |
| ADR-024 | `[50]` crítica ou não — **parcialmente superseded pelo ADR-030** |
| ADR-025 | spans internos |
| ADR-026 | estorno — ajustado pelo ADR-030 |
| ADR-027 | pânico no Go — sem efeito desde o ADR-034 |
| ADR-028 | registro por tipo ou fábrica — **superseded pelo ADR-039** |
| ADR-029 | efeito depois da `spt` não muda o resultado — **parcialmente superseded pelo ADR-039** (saem os ganchos) |
| ADR-030 | `[50]` crítica com estorno automático |
| ADR-031 | abstrações de DI e options só em `Hosting` |
| ADR-032 | Go publicado — **substituído pelo ADR-034** |
| ADR-033 | um assembly, um pacote — ajustado pelo ADR-035 |
| ADR-034 | só .NET 10 |
| ADR-035 | banco por chave — **parcialmente superseded pelo ADR-039** (runner) |
| ADR-036 | idempotência configurável — **superseded pelo ADR-040** |
| ADR-037 | API de exemplo — **ajustado pelo ADR-041** |
| ADR-038 | portas `IBks` |
| **ADR-039** | **terceira colheita: executor obrigatório e composição tipada** |
| **ADR-040** | **idempotência do motor, no banco, com cache só lido** |
| **ADR-041** | **release 1.0.0 com F1 a F5, pacote documental e critérios de construção** |
| **ADR-042** | **modo pendente** |
| **ADR-043** | **a `[30]` sai** |
| **ADR-044** | **uma base tipada por etapa** |
| **ADR-045** | **publicação, scripts em artefato separado e migrações** |
| **ADR-046** | **API de exemplo em três domínios** |
| **ADR-047** | **forma da composição e da sessão** |
| **ADR-048** | **a sessão alinhada ao NQuantic 3.x: replay, telemetria, escopo e exposição** |
| **ADR-049** | **o esquema SQL alinhado ao NQuantic 3.x: sem journal separado, schema `bks`, estorno no `Execute`** |
| `ADR-050` | o bit `Register` segue o tipo do executor — **superseded pelo `ADR-054`** |
| ADR-051 | os passos da recuperação vêm da trilha da chave |
| ADR-052 | o contrato das rotinas e da `spt` fechado para as TASKs do esquema |
| **ADR-053** | **a transação em quatro FEATs e o contrato do executor** — parcialmente superseded pelo `ADR-054` |
| **`ADR-054`** | **um executor só, e o catálogo decide log, idempotência e onde mora a regra** |
| **`ADR-055`** | **a causa do cancelamento é `Infrastructure`, e o erro da aplicação tem origem `Application`** — completado pelo `ADR-057` |
| `ADR-056` | o erro da `spt` leva a fonte que ela declarou, por um construtor interno |
| `ADR-057` | o cancelamento da chamada tem o código `50203` |
| `ADR-058` | os nomes públicos da mensagem e da semente ficam; o `From` passa a ser genérico |
| `ADR-059` | os códigos de erro do motor viram constantes públicas antes do 1.0.0 |
| `ADR-060` | a chave e a trilha não têm chave estrangeira; quem limpa remove as duas juntas |
| `ADR-061` | o NSU do log se chama `TransactionSeqLogId` e viaja no contexto na decisão; completa o ADR-053 |

---

## Onde estão as coisas

| O que | Onde |
|---|---|
| **Contexto consolidado** | `docs/canonical/CONTEXT.md` — **v25, rascunho**; critério em `docs/prompts/prompt-canonize-2026-12-03.md` |
| Plano de fechamento | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md` |
| PRD | `docs/canonical/PRD-bks-motor-sdk.md` — **v14, rascunho**, sobre o CONTEXT v22 |
| Versões anteriores | `docs/history/` — CONTEXT v1 a v21, PRD v1 e v3 a v12, FEATs de guardas v1 |
| Specs | `specs/features/FEAT-guardas-de-arquitetura.md` e `specs/features/FEAT-composicao-e-sessao.md` — **concluídas**; os dois `TEST` aprovados. `specs/features/FEAT-esquema-sql.md` — **concluída**; o `TEST` aprovado, com 21 cenários e 14 bordas. `specs/features/FEAT-idempotencia-replay-cache.md` e o `TEST` dela — **concluídos** em 2026-12-03 |
| Documentos normativos | `docs/canonical/PACOTES.md` (sem o cache distribuído; DI, `Npgsql` e `Testcontainers.PostgreSql` com versão) e `docs/canonical/VOCABULARIO.md` (34 tipos, 28 `entregue`) |
| Código | `app/dotnet/` — solution, API de exemplo em `samples/Bks.Engine.Sample.Api/`, `Bks.Engine` com a composição em `Hosting/` e `Diagnostics/`, o resultado em `Sessions/Results/`, a sessão em `Sessions/`, as portas em `Extensibility/`, a abertura em `Internal/Session/`, as portas internas em `Internal/Ports/` e a política do PostgreSQL em `Internal/Database/PostgreSql/`, e `Internal/` no layout do 3.0.0; `Bks.Engine.Tests` com o leitor de documentos, as guardas de pureza de domínio, fronteira de transporte, pureza de porta, superfície pública, baseline de pacotes, orçamento de comentário e vocabulário |
| Scripts SQL | `app/sql/postgresql/` — `tables/`, `functions/`, `procedures/`, `version/`, `verify/`, `templates/`, `samples/` e `migrations/` vazia; o roteiro em `app/sql/README.md` |
| Tasks | `specs/tasks/TASK-001` a `TASK-129`; 001 a 124 e 129 concluídas; índices da 4a em `INDEX-transacao-executor.md` e `INDEX-correcoes-4a.md`, e do reenvio e cache em `INDEX-idempotencia-replay-cache.md` |
| Decisões | `decisions/ADR-001.md` a `ADR-061.md` |
| Material bruto | `docs/input/notas/` — doze notas; `ADOCAO-NQUANTIC-V3-2.md` é a quarta colheita |
| Auditoria da consolidação | `docs/prompts/prompt-canonize-2026-12-02.md` |
| Pareceres de manutenibilidade | `outputs/maintainability/`, de 2026-11-24 e de 2026-12-01, e o `backlog-1.0.0.md`; critério em `docs/prompts/prompt-maintainability-2026-12-01.md`, e os scripts de medição em `docs/prompts/maintainability-tools/` |
| Fundamentação | `outputs/references/bks-motor-sdk_fundamentacao_v2_2026-12-01.html` e o catálogo JSON ao lado; a v1 segue na mesma pasta |
| Divergências entre o kit e o motor | `outputs/run/divergencias-kit.md`, aplicadas |
| Motor de referência | `X:/2brains/repos/w3/nquantic` — colhido até o motor 4.0.0 (tag `v4.0.0`, `3177b08`), as decisões 078 a 114, 122 e 123 do NQuantic e o parecer de 2026-11-08 |

---

## Nota sobre acentuação

Os ADRs de 001 a 007 e o `JOURNAL.md` até 2026-09-08 estão sem acentuação. O material de 2026-09-09
em diante segue a grafia correta. Converter o material antigo é decisão do autor.
