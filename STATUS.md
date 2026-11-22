# STATUS (estado do projeto) — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-11-21, executor único do NQuantic 4.0.0 adotado; a FEAT (especificação de
> feature) 4a e o TEST (especificação de teste) aguardam reaprovação

---

## Em uma frase

**A 4a adotou o executor único do NQuantic 4.0.0**: uma base só, toda transação percorre `Validate`,
regra, `Execute` e `Confirm`, e o catálogo decide log, idempotência e se a regra mora na aplicação ou na
`spt`. A decisão está em `decisions/ADR-054.md`. A FEAT e o `TEST` da 4a voltaram a rascunho, ajustados —
82 critérios de aceite, 66 cenários e 20 bordas — e **esperam a reaprovação do autor**. As 29 TASKs, de
059 a 087, estão ajustadas. Três das seis FEATs do 1.0.0 seguem concluídas: guardas, composição e sessão,
e esquema SQL.

---

## Fase atual

**Especificação da 4a, `FEAT-transacao-executor`: revista pelo executor único; FEAT e `TEST` em
rascunho, TASKs ajustadas.** Última verificação, de 2026-11-17:

```
dotnet test Bks.Engine.slnx → total: 283 · falhou: 0 · ignorados: 0
```

Nesta sessão nada rodou: nem build, nem teste, nem `writing_guard`. Só specs e ADRs mudaram; o código de
produção é o mesmo.

| Peça | Estado |
|---|---|
| CONTEXT | v18, rascunho; **defasado** pelos `ADR-053` e `ADR-054` e pelas specs da 4a |
| PRD (documento de requisitos do produto) | v11, rascunho, sobre o CONTEXT v17; sem os `ADR-052`, `ADR-053` e `ADR-054` |
| FEAT das guardas | **concluída**: TASKs 001 a 028 |
| FEAT de composição e sessão | **concluída**: TASKs 029 a 042 |
| FEAT de esquema SQL | **concluída**: TASKs 043 a 058; a regra 21 segue o catálogo, e as mudanças do esquema entram pelas TASKs 059 e 060 |
| FEAT 4a, executor e caminho feliz | **rascunho**, revista pelo executor único; `TEST` **rascunho**; TASKs 059 a 087 ajustadas, índice em `specs/tasks/INDEX-transacao-executor.md` |
| FEATs 4b, 4c e 4d | a especificar; a 4c herda o modo pendente que exige log e o estorno de linha de log sem chave |
| FEATs de telemetria e de publicação e documentação | a especificar |

---

## O que trava

### Reaprovação da FEAT 4a e do TEST

A `FEAT-transacao-executor` e o `TEST-transacao-executor` voltaram a rascunho com o executor único. O
autor revisa e aprova antes do commit e do `/bks:loop`. O que mudou:

- uma base só, `BksTransactionalExecutor`; sai o `BksDirectExecutor`, e os tipos públicos vão de 12 a 11;
- três colunas no catálogo, `writes_log`, `uses_idempotency` e `rule_in_spt`, `NOT NULL` sem padrão, com
  um `CHECK` de que a idempotência exige log;
- a chave opcional, com o `40007` depois do catálogo, e o log aceitando a chave nula;
- o modo da regra vai à `spt` pelo `p_context`, como `{"bks": {"rule_in_spt": …}}`, gravado no log;
- `CLINIC.DOCTOR.CREATE` com a regra na `spt`: recusa `62301` no `Validate` e no `Execute`, sobre um
  índice único, com o cenário 66 para a corrida;
- regras novas, de 79 a 84; critérios `CA-73` a `CA-82`; cenários 57 a 66; bordas `E19` e `E20`.

### Canônico defasado

O `docs/canonical/CONTEXT.md` v18 é anterior aos `ADR-053` e `ADR-054`, às emendas dos `ADR-014`,
`ADR-050` e `ADR-052`, à `FEAT-transacao-executor`, ao `TEST-transacao-executor`, às TASKs 059 a 087 e ao
ajuste da `FEAT-esquema-sql`: 38 arquivos mais novos que ele. Quem destrava é o `/bks:canonize`, depois
da reaprovação.

### Harvest pendente

O projeto tem ADR ou caso mais novo que o último `/bkhar:harvest`, segundo o `harvest.py stale` de
2026-11-17. Não bloqueia nada.

### Hook de documentação do kit

O `dod_docs.py` do kit bks procura README e ARCHITECTURE pelo nome no `git status --porcelain`. Pasta
inteira fora do git aparece como uma linha só, e o hook bloqueia por engano. A correção no kit é
`git status --porcelain -uall`; fica para quem mantém o kit.

### Hook de escrita do repositório

O guarda de escrita toma o diretório atual da sessão como raiz do projeto. Com a sessão em
`app/dotnet/` ou em `specs/`, ele recusa a escrita fora dali. Rodar comandos com caminho absoluto, sem
`cd`, evita o bloqueio.

### Artefatos do release — sem decisão pendente

- códigos de erro: recusas de decisão, `[50]` crítica, cache crítico, procedure ausente, `rehydrate`
  nulo, modo pendente sem log;
- nomes dos tipos do envelope, da semente e do contexto da transação, fora do `VOCABULARIO.md`;
- lista completa dos nomes de telemetria nas Semantic Conventions, com os da sessão, hoje internos;
- suíte de conformidade do cache e o cache em memória da API de exemplo;
- pipeline de publicação: tag, `pack`, registro e anexo dos scripts.

---

## Próximo passo

1. **Reaprovar** a `FEAT-transacao-executor` e o `TEST-transacao-executor`, e marcar os dois como
   aprovados.
2. **Commit** das specs da 4a, dos `ADR-053` e `ADR-054`, das emendas dos `ADR-014`, `ADR-050` e
   `ADR-052`, do ajuste da `FEAT-esquema-sql`, do `PACOTES.md` e dos dois testes de guarda.
3. **`/bks:loop` da TASK-059** e seguir o índice. Alguns pares podem não começar em vermelho — os
   cenários 49, 55 e 56 e parte da TASK-075 —; as TASKs mandam registrar isso no Status delas.
4. `/bks:canonize` e `/bks:prd`, para o canônico e o PRD absorverem os `ADR-052`, `ADR-053` e `ADR-054`.

**Depois do 1.0.0:** SQL Server, como minor, pelos `ADR-035` e `ADR-041`.

**Fora do motor:** a skill `nqsdk` descreve a 2.x do motor NQuantic; o aprendizado está em
`docs/canonical/CONTEXT.md` § Divergências com skills, para quem mantém a skill.

**Git:** o último commit é o `e786639`, o canonize v18. Tudo o que as sessões de 2026-11-17 e 2026-11-21
produziram está fora de commit.

---

## Decisões desta sessão

| Decisão | Onde ficou |
|---|---|
| A constante do motivo da recusa de autorização é `AuthorizationRefusalTag = "bks.authorization.refusal"` | TASK-068; regra 68 da FEAT |
| A borda `E17` sai da TASK-087 para o par 083/084, automatizada com `ActivityListener`; a 083 depende também da 080 | TASKs 083, 084 e 087; índice |
| Um executor só; a consulta é transação completa e compensa como a gravação | `decisions/ADR-054.md`, itens 1 a 3 |
| `writes_log`, `uses_idempotency` e `rule_in_spt` no catálogo, `NOT NULL` sem padrão, com `CHECK` de que a idempotência exige log | `decisions/ADR-054.md`, itens 4 a 7 |
| Chave opcional, com o `40007` depois do catálogo; log com chave nula | `decisions/ADR-054.md`, itens 8 e 13 |
| A regra na aplicação ou na `spt`, por código, sem `@pChamador` nem procedure de orquestração; o modo vai pelo `p_context`; paridade para quem tem os dois modos | `decisions/ADR-054.md`, itens 9, 10 e 14 |
| O modo pendente exige log, com o código da recusa na 4c | `decisions/ADR-054.md`, item 11 |
| A base pública segue `BksTransactionalExecutor` | `decisions/ADR-054.md`, item 15 |
| O `p_payload_out` como entrada e saída, do NQuantic, não entra | `decisions/ADR-054.md`, alternativas |
| `CLINIC.DOCTOR.CREATE` com a regra na `spt`, `62301`, revalidada por índice único no `Execute` | regra 84 da FEAT; TASKs 083 e 084 |

---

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
| `ADR-050` | o bit `Register` segue o tipo do executor — **superseded pelo `ADR-054`** |
| ADR-051 | os passos da recuperação vêm da trilha da chave |
| ADR-052 | o contrato das rotinas e da `spt` fechado para as TASKs do esquema |
| **ADR-053** | **a transação em quatro FEATs e o contrato do executor** — parcialmente superseded pelo `ADR-054` |
| **`ADR-054`** | **um executor só, e o catálogo decide log, idempotência e onde mora a regra** |

---

## Onde estão as coisas

| O que | Onde |
|---|---|
| **Contexto consolidado** | `docs/canonical/CONTEXT.md` — **v18, rascunho**, defasado pelos `ADR-053` e `ADR-054` e pela 4a |
| PRD | `docs/canonical/PRD-bks-motor-sdk.md` — **v11, rascunho** |
| Versões anteriores | `docs/history/` — CONTEXT v1 a v17, PRD v1 e v3 a v10, FEATs de guardas v1 |
| Specs | `specs/features/FEAT-guardas-de-arquitetura.md` e `specs/features/FEAT-composicao-e-sessao.md` — **concluídas**; os dois `TEST` aprovados. `specs/features/FEAT-esquema-sql.md` — **concluída**; o `TEST` aprovado, com 21 cenários e 14 bordas |
| Documentos normativos | `docs/canonical/PACOTES.md` (sem o cache distribuído; DI, `Npgsql` e `Testcontainers.PostgreSql` com versão) e `docs/canonical/VOCABULARIO.md` (32 tipos, 17 `entregue`) |
| Código | `app/dotnet/` — solution, API de exemplo em `samples/Bks.Engine.Sample.Api/`, `Bks.Engine` com a composição em `Hosting/` e `Diagnostics/`, o resultado em `Sessions/Results/`, a sessão em `Sessions/`, as portas em `Extensibility/`, a abertura em `Internal/Session/`, as portas internas em `Internal/Ports/` e a política do PostgreSQL em `Internal/Database/PostgreSql/`, e `Internal/` no layout do 3.0.0; `Bks.Engine.Tests` com o leitor de documentos, as guardas de pureza de domínio, fronteira de transporte, pureza de porta, superfície pública, baseline de pacotes, orçamento de comentário e vocabulário |
| Scripts SQL | `app/sql/postgresql/` — `tables/`, `functions/`, `procedures/`, `version/`, `verify/`, `templates/`, `samples/` e `migrations/` vazia; o roteiro em `app/sql/README.md` |
| Tasks | `specs/tasks/TASK-001` a `TASK-058` — concluídas; `TASK-059` a `TASK-087` da 4a, ajustadas ao executor único, pendentes; índice em `INDEX-transacao-executor.md` |
| Decisões | `decisions/ADR-001.md` a `ADR-054.md` |
| Material bruto | `docs/input/notas/` — doze notas; `ADOCAO-NQUANTIC-V3-2.md` é a quarta colheita |
| Auditoria da consolidação | `docs/prompts/prompt-canonize-2026-11-17.md` |
| Motor de referência | `X:/2brains/repos/w3/nquantic` — colhido até o motor 4.0.0 (tag `v4.0.0`, `3177b08`), as decisões 078 a 114, 122 e 123 do NQuantic e o parecer de 2026-11-08 |

---

## Nota sobre acentuação

Os ADRs de 001 a 007 e o `JOURNAL.md` até 2026-09-08 estão sem acentuação. O material de 2026-09-09
em diante segue a grafia correta. Converter o material antigo é decisão do autor.
