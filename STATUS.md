# STATUS — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-11-16, terceira passada do dia

---

## Em uma frase

**A FEAT de composição e sessão está concluída**: o consumidor compõe o motor com `AddBksEngine`, sem
I/O, e abre uma sessão pela cascata de oito passos, com identidade, segredo, política de conexão do
PostgreSQL, data de referência e telemetria, alinhada ao motor NQuantic 3.x pelo ADR-048. A API de
exemplo sobe com os três domínios e devolve `422` com a coleção. A FEAT de esquema SQL está aprovada,
alinhada ao NQuantic 3.x pelo ADR-049 e ajustada pelo ADR-050, que tira o bit `Register` da consulta:
o executor transacional sempre registra, o direto nunca. O CONTEXT v17 e o PRD v11 absorveram o esquema
e as decisões até o ADR-051, e o `TEST` do esquema espera aprovação.

---

## Fase atual

**FEAT de composição e sessão concluída: TASKs 029 a 042.** Última verificação, em 2026-10-28:

```
0 Aviso(s) · 0 Erro(s)
total: 189 · falhou: 0 · concluído com êxito: 189 · ignorados: 0
dotnet pack Bks.Engine.slnx → Bks.Engine.1.0.0.nupkg — um pacote; a API de exemplo não gera pacote
API de exemplo: /wallet, /gym e /clinic → 204 · 422 com 70001 sem X-User-Id · 422 com 40001 sem X-Device-Id
writing_guard: 0 achado(s) nos dois README e no ARCHITECTURE
```

| Peça | Estado |
|---|---|
| CONTEXT | v17, rascunho, em dia com `specs/` e `decisions/`; a v16 em `docs/history/` |
| PRD | v11, rascunho, sobre o CONTEXT v17; a v10 em `docs/history/` |
| FEAT das guardas | **concluída**: TASKs 001 a 028 |
| FEAT de composição e sessão | **concluída**: TASKs 029 a 039, mais 040 a 042 do ADR-048 |
| FEAT de esquema SQL | **aprovada**, ajustada em 2026-11-16 pelos ADR-050 e 051; `TEST` em **rascunho**; TASKs a gerar |
| FEATs de transação, telemetria, publicação e documentação | a especificar |

A superfície pública tem 17 tipos `entregue` no `VOCABULARIO.md`, e a lista aprovada confere com o XML
do compilador. `IBksAuthorizer` e `IBksCipher` seguem `planejado`, para a FEAT de transação.

---

## O que trava

### O `TEST` do esquema SQL espera aprovação

`specs/tests/TEST-esquema-sql.md` tem 21 cenários e 14 bordas. Com a aprovação, saem as TASKs; a
primeira fixa a versão do `Testcontainers.PostgreSql`, com o aval do autor. O Docker desta máquina
respondeu, versão 26.1.1.

### Hook de documentação do kit

O `dod_docs.py` do kit bks procura README e ARCHITECTURE pelo nome no `git status --porcelain`. Pasta
inteira fora do git aparece como uma linha só, e o hook bloqueia por engano. Aqui, `app/dotnet/` foi
marcado com `git add -N`. A correção no kit é `git status --porcelain -uall`; fica para quem mantém o kit.

### Artefatos do release — sem decisão pendente

- template da `spt` em PL/pgSQL; DDL do journal, do log, da idempotência e do catálogo, com
  `timeout_seconds`, os valores do `status` da chave (aguardando incluído) e o índice único parcial do
  estorno ativo;
- códigos de erro: recusas de decisão e de estorno, `[50]` crítica, cache crítico, procedure ausente,
  `rehydrate` nulo, ação que grava sem chamar a `spt`, segunda chamada à `spt`;
- nomes dos tipos do envelope, da semente e do contexto da transação, fora do `VOCABULARIO.md`;
- lista completa dos nomes de telemetria nas Semantic Conventions, com os da sessão, hoje internos;
- suíte de conformidade do cache e o cache em memória da API de exemplo;
- pipeline de publicação: tag, `pack`, registro e anexo dos scripts;
- versão de `JsonSchema.Net`.

---

## Próximo passo

1. **Aprovar o `TEST-esquema-sql.md`** e gerar as TASKs dele; depois `/bks:loop` delas.
2. Depois, a FEAT de transação: o registro tipado, os executores, a autorização, a cifra e as nove
   transações dos três domínios da API de exemplo, sem `IsReplay` e sem journal de três tabelas. Entram
   como meta as lições do parecer NQ de 08/11: contexto da transação sem estado mutável, teto de saltos
   da sessão ao driver e teto de tamanho do runner e do matcher.

**Depois do 1.0.0:** SQL Server, como minor [ADR-035, ADR-041].

**Fora do motor:** a skill `nqsdk` descreve a 2.x do NQ; o aprendizado do 3.0.0 está em
`docs/canonical/CONTEXT.md` § Divergências com skills, para quem mantém a skill.

**Git:** o último commit é `75da0cf`; todo o trabalho desde 2026-09-10, inclusive `app/dotnet/` e os
ADR-012 a 051, está fora de commit. `app/dotnet/` está marcado com `git add -N`, sem conteúdo no índice.

---

## Decisões desta sessão

| Decisão | Onde ficou |
|---|---|
| Do NQ 3.1.0, o tempo limite por transação e a confirmada que não se desfaz já estavam no BKS | `decisions/ADR-039.md` |
| Do NQ 3.1.1, o domínio de erros do SPA não entra: é de um banco, não de um motor genérico | `docs/input/notas/ADOCAO-NQUANTIC-V3-2.md` |
| Do NQ 3.2.0, o log pelo catálogo entra adaptado: o tipo do executor decide o bit `Register`, sem coluna nova; a `spt` que persiste declara `c_persists` e recusa a chamada sem o bit com `50600` | `decisions/ADR-050.md` |
| A FEAT de esquema ganha a regra 21, a `spt_sample_note_read` e o `CA-25`; o `TEST`, o cenário 21 e as bordas `E13` e `E14` | `specs/features/FEAT-esquema-sql.md`, `specs/tests/TEST-esquema-sql.md` |
| O estado recuperado continua trazendo os passos, lidos da trilha da chave pela `bks.fcn_idempotency_attempt` | `decisions/ADR-051.md`; FEAT regra 12, `CA-03`, `CA-16`; `TEST` cenários 2 e 13 |
| O CONTEXT v17 tira o journal de todas as seções; o estorno por transação tem `spt` própria, com a marca no `Execute` | `docs/canonical/CONTEXT.md`, `docs/prompts/prompt-canonize-2026-11-16.md` |
| O PRD v11 absorve os ADR-046 a 051: R50 revogado; R122 e R123 novos; RN47 novo; sem marca de replay; `422` no exemplo; nenhuma questão em aberto | `docs/canonical/PRD-bks-motor-sdk.md` |

---

## O que o motor é, em resumo

Componente reusável que padroniza fluxo transacional em APIs e serviços sobre banco relacional —
**PostgreSQL primeiro** —, falando com o banco **só por stored procedure**. **O motor conduz a
transação, a aplicação decide o negócio, a `spt` faz o ACID.** A régua da construção é a do NQuantic
3.0.0: um desenvolvedor pleno deduz onde cada coisa está.

| Peça | Como ficou |
|---|---|
| Plataforma | **.NET 10 só**; um assembly e um pacote, `Bks.Engine` [ADR-033, ADR-034] |
| Banco | **PostgreSQL / Supabase** por padrão, conexão direta, escolhido por chave nas options [ADR-015, ADR-035] |
| Entregável | pacote no GitLab Package Registry **mais** scripts SQL em artefato da mesma release [ADR-045] |
| Antes do pipeline | identidade na sessão e autorização por transação [ADR-017, ADR-038] |
| Pipeline | `[10]` validação pura · `[20]` idempotência (executor transacional) · `[40]` executor · `[50]` crítica ou não [ADR-039, 040, 043, 030] |
| Executor | transacional ou direto; cada ação envolve a `spt`; o efeito depois da `spt` não muda o resultado [ADR-039, ADR-029] |
| Modos | completo, avaliação, pendente com decisão posterior [ADR-039, ADR-042] |
| Actions | `Validate` · `Execute` · `Confirm` · `Cancel` — bitmask; `Register` interno, só no executor transacional [ADR-007, ADR-050] |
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
| ADR-009 | erro — **parcialmente superseded pelo ADR-017** |
| ADR-010 | log em dois campos — **parcialmente superseded pelo ADR-016** |
| ADR-011 | o cliente encadeia — **superseded pelo ADR-039** |
| ADR-012 | três documentos — **substituído pelo ADR-034** |
| ADR-013 | detalhe de linguagem contra regra — **ajustado pelo ADR-022** |
| ADR-014 | segunda colheita — **parcialmente superseded pelos ADR-020, 039, 040, 042, 043 e 044** |
| ADR-015 | PostgreSQL e o layout da `spt` |
| ADR-016 | log como fonte de verdade — **parcialmente superseded pelo ADR-019** |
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
| **ADR-050** | **o bit `Register` segue o tipo do executor; a `spt` que persiste recusa a chamada sem ele** |
| **ADR-051** | **os passos da recuperação vêm da trilha da chave** |

---

## Onde estão as coisas

| O que | Onde |
|---|---|
| **Contexto consolidado** | `docs/canonical/CONTEXT.md` — **v17, rascunho**, em dia |
| PRD | `docs/canonical/PRD-bks-motor-sdk.md` — **v11, rascunho** |
| Versões anteriores | `docs/history/` — CONTEXT v1 a v16, PRD v1 e v3 a v10, FEATs de guardas v1 |
| Specs | `specs/features/FEAT-guardas-de-arquitetura.md` e `specs/features/FEAT-composicao-e-sessao.md` — **concluídas**; os dois `TEST` aprovados. `specs/features/FEAT-esquema-sql.md` — **aprovada**; o `TEST` em rascunho, com 21 cenários e 14 bordas |
| Documentos normativos | `docs/canonical/PACOTES.md` (sem o cache distribuído; DI e `Npgsql` com versão) e `docs/canonical/VOCABULARIO.md` (32 tipos, 17 `entregue`) |
| Código | `app/dotnet/` — solution, API de exemplo em `samples/Bks.Engine.Sample.Api/`, `Bks.Engine` com a composição em `Hosting/` e `Diagnostics/`, o resultado em `Sessions/Results/`, a sessão em `Sessions/`, as portas em `Extensibility/`, a abertura em `Internal/Session/`, as portas internas em `Internal/Ports/` e a política do PostgreSQL em `Internal/Database/PostgreSql/`, e `Internal/` no layout do 3.0.0; `Bks.Engine.Tests` com o leitor de documentos, as guardas de pureza de domínio, fronteira de transporte, pureza de porta, superfície pública, baseline de pacotes, orçamento de comentário e vocabulário |
| Tasks | `specs/tasks/TASK-001` a `TASK-042` — todas concluídas |
| Decisões | `decisions/ADR-001.md` a `ADR-051.md` |
| Material bruto | `docs/input/notas/` — doze notas; `ADOCAO-NQUANTIC-V3-2.md` é a quarta colheita |
| Auditoria da consolidação | `docs/prompts/prompt-canonize-2026-11-16.md` |
| Motor de referência | `X:/2brains/repos/w3/nquantic` — colhido até o motor 3.2.0 (`ed6786d`, branch `docs/v3`), as ADR-078 a 114 NQ e o parecer de 2026-11-08 |

---

## Nota sobre acentuação

Os ADRs de 001 a 007 e o `JOURNAL.md` até 2026-09-08 estão sem acentuação. O material de 2026-09-09
em diante segue a grafia correta. Converter o material antigo é decisão do autor.
