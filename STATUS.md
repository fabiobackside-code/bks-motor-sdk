# STATUS (estado do projeto) — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-12-07, 4c-2 concluída: TASKs 130 a 143 feitas e validadas

---

## Em uma frase

**O motor conduz a transação inteira no PostgreSQL, com compensação, reenvio, a execução pendente com
decisão posterior, a recuperação, o encerramento da chave presa e o estorno como operação do motor.** A 4c-2
fechou com os 26 critérios conferidos. Faltam a 4d, a telemetria, a revisão e a publicação.

---

## Fase atual

**4c-2 concluída em 2026-12-07.** Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte em
`total: 897 · falhou: 0 · concluído com êxito: 897 · ignorados: 0`. A FEAT (especificação de feature), o TEST
e o índice estão marcados como concluídos, e os critérios CA-01 a CA-26 estão todos implementados.

| TASK | Entrega | Testes ao fim |
|---|---|---|
| 130 a 135 | renomes, superfície, SQL da chave e da recuperação, testes da recuperação | 846 · 22 previstas |
| 136 | `RecoverAsync` e `RecoverByKeyAsync`; o `Cancel` que falhou gravado na trilha com `50204` | 850 · 0 |
| 137 e 138 | `CloseUnknownAsync`, o encerramento da execução desconhecida | 867 · 0 |
| 139 e 140 | `ReverseAsync`, com a original conferida antes da `spt` e a ligação conferida na composição | 889 · 0 |
| correção | o encerramento concluído só sem linha no log, sob o lock da chave (`p_close_unlogged`) | 896 · 0 |
| 141 | `WALLET.PAYMENT.REVERSAL` e as rotas na API de exemplo; recusa `60708` nas `spt` que gravam | 897 · 0 |
| 142 | README e ARCHITECTURE do motor, README do SQL e do exemplo; guarda de escrita com 0 achado | 897 · 0 |
| 143 | validação de ponta a ponta, CA-01 a CA-26 | 897 · 0 |

Commits de `3038429` a `d7f3a4c`. A TASK-136 levou duas tentativas, registradas em
`sessions/2026-12-07-loop.md`; as demais passaram na primeira.

| Peça | Estado |
|---|---|
| CONTEXT | **v26**, rascunho, de 2026-12-03; defasado pela 4c-1 e pela 4c-2 concluídas |
| Plano de fechamento | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md`; a tabela ainda marca T-08 a T-13 como pendentes |
| PRD (documento de requisitos do produto) | **v14**, rascunho, de 2026-12-01, sobre o CONTEXT v22 |
| FEATs das guardas, composição, esquema SQL, 4a, reenvio e cache, 4c-1 e 4c-2 | **concluídas**: TASKs 001 a 143 |
| FEATs 4d, telemetria, publicação e documentação | a especificar |

---

## O que trava

### Canônico defasado

O `docs/canonical/CONTEXT.md` v26 é anterior ao fechamento da 4c-1 e a toda a 4c-2: a
`FEAT-pendente-decisao`, a `FEAT-recuperacao-estorno`, os dois TEST (especificações de teste), os dois
índices, as TASKs 125 a 143 e o `ADR-062` são mais novos que ele. Quem destrava é o `/bks:canonize`.

O autor pediu para concluir o motor antes de qualquer acerto de consistência de documentação. Os
desalinhamentos conhecidos ficam registrados aqui, sem trabalho: o `CLAUDE.md` aponta para
`outputs/ARCH-bks-motor-sdk.md`, que não existe, e a tabela do plano está atrasada.

### Desvios da 4c-2 que o canônico precisa levar

- Estornar o próprio estorno recusa com `40012`, e não com `40013`.
- O passo do encerramento na trilha fica com a action `Execute`; não há action de encerramento na máscara.
- O reenvio de um estorno concluído passa pela leitura da chave no `ReversalCheck`, antes da conferência.
- O exemplo criou a recusa `62105`, para a original que não é um pagamento debitado.
- O encerramento é condicional no SQL: só conclui com a chave em andamento e sem linha no log.

### Parecer de manutenibilidade: as três aplicações em Atenção

O `/bks:maintainability` de 2026-12-01, sobre o `23d1ffc`, deu `bks-engine` 58,5,
`bks-engine-sample-api` 65,0 e `bks-sql` 64,5, os três na faixa Atenção. O backlog aprovado,
`outputs/maintainability/backlog-1.0.0.md`, põe cada ação numa classe. Quem confirma as projeções é a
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
Docker Desktop no ar, eles caem com `DockerUnavailableException`. O Docker Desktop não sobe sozinho com o
Windows.

### Hooks do kit

- O `dod_docs.py` procura README e ARCHITECTURE pelo nome no `git status --porcelain`, e uma pasta inteira
  fora do git aparece como uma linha só. A correção no kit é `git status --porcelain -uall`.
- O guarda de escrita recusa tipo público novo enquanto o README e o ARCHITECTURE não forem tocados na
  mesma entrega; documente antes de criar o arquivo.
- O guarda de segredo recusa comando de shell que contém um ponto seguido de `Key` ou `key`; passe código
  assim por script num arquivo.
- O guarda de escrita PT-BR não tem script no repositório; a TASK-142 usou o `writing_guard.py` do plugin
  `bks`, sem `.bks/siglas-conhecidas.txt`.

### Harvest pendente

O projeto tem ADR ou caso mais novo que o último `/bkhar:harvest`, de 2026-11-17. Não bloqueia nada.

## Próximo passo

1. **`/bks:canonize`** para levar a 4c-1 e a 4c-2 ao CONTEXT, com os desvios listados acima.
2. **T-14 e T-15:** especificar a 4d e a telemetria pelo `/bks:spec`.
3. **T-16 a T-18:** revisão, refatoração e publicação.

## Decisões desta sessão

| Decisão | Onde ficou |
|---|---|
| O motor grava na trilha o `Cancel` da compensação que falhou, com `50204`, sem mudar a chave | `ADR-062`, item 5; FEAT 4c-2, regra 46 e CA-03 |
| O encerramento só conclui sob o lock da chave, com ela em andamento e sem linha no log; senão `60707` | commit `5515fb5`; TASK-138, correção posterior |
| As `spt` do exemplo que gravam log seguem o template, com a recusa `60708` | TASK-141 |
| O estorno não confere quem fez a original: o back-office identifica a original pelo NSU e pelo código, com a permissão do código de estorno; reconfirmado depois do achado de IDOR (acesso a objeto de outro usuário) da revisão automática | `ADR-062`, item 3 |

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
| `ADR-061` | o NSU do log se chama `TransactionSeqLogId` e viaja no contexto na decisão; completa o ADR-053 — o `BksPendingKey` renomeado pelo `ADR-062` |
| **`ADR-062`** | **recuperação, encerramento da chave presa e estorno como operações do motor** |

---

## Onde estão as coisas

| O que | Onde |
|---|---|
| **Contexto consolidado** | `docs/canonical/CONTEXT.md` — **v26, rascunho**; critério em `docs/prompts/prompt-canonize-2026-12-03b.md` |
| Plano de fechamento | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md` |
| PRD | `docs/canonical/PRD-bks-motor-sdk.md` — **v14, rascunho**, sobre o CONTEXT v22 |
| Versões anteriores | `docs/history/` — CONTEXT v1 a v21, PRD v1 e v3 a v12, FEATs de guardas v1 |
| Specs | `specs/features/FEAT-guardas-de-arquitetura.md` e `specs/features/FEAT-composicao-e-sessao.md` — **concluídas**; os dois `TEST` aprovados. `specs/features/FEAT-esquema-sql.md` — **concluída**; o `TEST` aprovado, com 21 cenários e 14 bordas. `specs/features/FEAT-idempotencia-replay-cache.md` e o `TEST` dela — **concluídos** em 2026-12-03. `specs/features/FEAT-pendente-decisao.md` e `specs/features/FEAT-recuperacao-estorno.md`, com os `TEST` delas — **concluídos** |
| Documentos normativos | `docs/canonical/PACOTES.md` (sem o cache distribuído; DI, `Npgsql` e `Testcontainers.PostgreSql` com versão) e `docs/canonical/VOCABULARIO.md` (34 tipos, 28 `entregue`) |
| Código | `app/dotnet/` — solution, API de exemplo em `samples/Bks.Engine.Sample.Api/`, `Bks.Engine` com a composição em `Hosting/` e `Diagnostics/`, o resultado em `Sessions/Results/`, a sessão em `Sessions/`, as portas em `Extensibility/`, a abertura em `Internal/Session/`, as portas internas em `Internal/Ports/` e a política do PostgreSQL em `Internal/Database/PostgreSql/`, e `Internal/` no layout do 3.0.0; `Bks.Engine.Tests` com o leitor de documentos, as guardas de pureza de domínio, fronteira de transporte, pureza de porta, superfície pública, baseline de pacotes, orçamento de comentário e vocabulário |
| Scripts SQL | `app/sql/postgresql/` — `tables/`, `functions/`, `procedures/`, `version/`, `verify/`, `templates/`, `samples/` e `migrations/` vazia; o roteiro em `app/sql/README.md` |
| Tasks | `specs/tasks/TASK-001` a `TASK-143`; todas concluídas; índices da 4a em `INDEX-transacao-executor.md` e `INDEX-correcoes-4a.md`, do reenvio e cache em `INDEX-idempotencia-replay-cache.md`, da 4c-1 em `INDEX-pendente-decisao.md` e da 4c-2 em `INDEX-recuperacao-estorno.md` |
| Decisões | `decisions/ADR-001.md` a `ADR-062.md` |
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
