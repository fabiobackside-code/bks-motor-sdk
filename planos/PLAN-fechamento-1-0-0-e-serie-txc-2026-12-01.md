# Plano de execução: fechamento do bks-motor-sdk 1.0.0 e da série sobre o contexto da transação

**Siglas.** TXC (Transaction Context, o contexto somente leitura da transação) · BKS (o kit de padrões de
engenharia do autor) · PRD (documento de requisitos do produto) · FEAT, TEST e TASK (especificação de
funcionalidade, de cenários e de tarefa) · ADR (registro de decisão) · LOOP (protocolo de até quatro
tentativas contra metas verificáveis) · ARCH (documento de arquitetura) · HEAD (último commit) · F5 (marco
de fechamento do release) · M01 a M04 (achados do parecer do componente) · IA (inteligência artificial) ·
IMPL, INFRA, DOCS (tipo de tarefa: implementação, infraestrutura, documentação).

**Tipo:** funcionalidade, com refatoração e documentação
**Complexidade:** complexa
**Status:** em execução
**Criado:** 2026-12-01
**Repositório:** `X:brains
eposacksideks-motor-sdk` · artigo em `X:brains\workbenchrtigosrtigo-txc\`
**Stack:** .NET 10 / C#, PostgreSQL 18, xUnit + Testcontainers

---

## §1 Visão geral

O plano leva o motor das dúvidas abertas ao 1.0.0 e a série TXC à versão de publicação. São seis fases.

- **A, decidir:** responder as dúvidas e regerar o CONTEXT v21 e o PRD v13.
- **B, medir:** avaliar o código pela régua do repertório BKS 1.0.0, aprovado em 27/11 no kit.
- **C, corrigir:** as correções da 4a e a refatoração que vem antes da 4b.
- **D, construir:** a 4b, a 4c, a 4d e a telemetria.
- **E, fechar:** revisão independente, publicação, documentação e avaliação final, com meta de 85 ou mais.
- **F, publicar:** confrontar os artigos com o motor final e fechar a versão de publicação.

As fases C e D seguem o rito do projeto. O `/bks:spec` gera FEAT, TEST e o índice de TASKs, e o
`/bks:loop` implementa. Cada tarefa de implementação é uma sessão de LOOP sobre o índice que a spec gerar.

O Docker Desktop precisa estar no ar: 70 testes de `Sql/` dependem dele.

---

## §2 Mapa de dependências

```
T-00 ──► T-01 ──► T-02 ──► T-03 ──► T-04 ──► T-05
                  └──► T-06 [PARALELO com T-02] ──► T-07
T-05 + T-07 ──► T-08 ──► T-09 ──► T-10 ──► T-11 ──► T-12 ──► T-13 ──► T-14 ──► T-15
T-15 ──► T-16 ──► T-17 ──► T-18 ──► T-19 [PARALELO com T-18]
T-17 + T-18 + T-19 ──► T-20 ──► T-21 ──► T-22
T-22 ──► T-23 ──► T-24 ──┐
              └──► T-25 ─┴──► T-26     (T-24 [PARALELO com T-25])
```

---

## §3 Tabela de tarefas

<!-- bks-escrita: ignorar -->

| Task | Descrição | Tipo | Deps | Est. Tokens | Status |
|---|---|---|---|---|---|
| T-00 | Commit do canonize, ADR-055 e pareceres de 24/11 | INFRA | — | ~2k | CONCLUÍDA |
| T-01 | Responder as dúvidas em aberto, gravar ADRs | ANALYSIS | T-00 | ~15k | CONCLUÍDA |
| T-02 | `/bks:canonize` → CONTEXT v21 | DOCS | T-01 | ~40k | CONCLUÍDA |
| T-03 | `/bks:prd` → PRD v13 | DOCS | T-02 | ~40k | CONCLUÍDA |
| T-04 | Parecer de base com o repertório 1.0.0 sobre o HEAD | ANALYSIS | T-03 | ~60k | CONCLUÍDA |
| T-05 | Backlog de melhoria: antes da 4b × F5 | ANALYSIS | T-04 | ~10k | CONCLUÍDA |
| T-06 | Divergências kit × motor (regras 14/16/17, `nqsdk`) | ANALYSIS | T-01 | ~15k | CONCLUÍDA |
| T-07 | Atualizar as skills no `prj-bks-kit` | DOCS | T-06 | ~20k | CONCLUÍDA |
| T-08 | `/bks:spec` emenda da 4a | DOCS | T-05, T-07 | ~40k | CONCLUÍDA |
| T-09 | `/bks:loop` emenda da 4a | IMPL | T-08 | ~150k+ | CONCLUÍDA |
| T-10 | `/bks:spec` 4b — idempotência, replay, cache | DOCS | T-09 | ~50k | CONCLUÍDA |
| T-11 | `/bks:loop` 4b | IMPL | T-10 | ~200k+ | CONCLUÍDA |
| T-12 | `/bks:spec` 4c — recuperação, pendente, decisão, estorno | DOCS | T-11 | ~50k | CONCLUÍDA |
| T-13 | `/bks:loop` 4c | IMPL | T-12 | ~200k+ | CONCLUÍDA |
| T-14 | `/bks:spec` + `/bks:loop` 4d — `[10]`, `[50]`, avaliação | IMPL | T-13 | ~150k+ | CONCLUÍDA |
| T-15 | `/bks:spec` + `/bks:loop` telemetria | IMPL | T-14 | ~100k+ | CONCLUÍDA |
| T-16 | Revisão independente do código inteiro | ANALYSIS | T-15 | ~60k | CONCLUÍDA |
| T-17 | Refatoração dos achados e do backlog F5 | REFACTOR | T-16 | ~120k+ | CONCLUÍDA |
| T-18 | Publicação: guardas do release, pack, scripts, pipeline | INFRA | T-17 | ~80k | CONCLUÍDA |
| T-19 | Pacote documental e exportador de trace no sample | DOCS | T-17 | ~80k | CONCLUÍDA |
| T-20 | Diagrama archify e `outputs/ARCH-bks-motor-sdk.md` | DOCS | T-18, T-19 | ~40k | CONCLUÍDA |
| T-21 | Avaliação final `/bks:maintainability` + fundamentação v2 | ANALYSIS | T-20 | ~60k | CONCLUÍDA |
| T-22 | `/bks:save` e preparo da tag 1.0.0 | INFRA | T-21 | ~10k | CONCLUÍDA |
| T-23 | Confronto dos artigos com o motor 1.0.0 | ANALYSIS | T-22 | ~25k | PENDENTE |
| T-24 | Revisão final da parte 1 | DOCS | T-23 | ~25k | PENDENTE |
| T-25 | Revisão final da parte 2, imagens e `serie-txc.html` | DOCS | T-23 | ~40k | PENDENTE |
| T-26 | Versão de publicação em `knowledge/raw/autorais/` | DOCS | T-24, T-25 | ~10k | PENDENTE |

---

## §4 Detalhamento das tarefas

### T-00 — Commit do trabalho de 24/11

**Artefato:** commit com ADR-055, ADR-009, CONTEXT v20 e v19 histórico, `outputs/`, `docs/prompts/`, STATUS e JOURNAL.
**Checklist:** [ ] `git status` limpo · [ ] mensagem em PT-BR, sem trailer de IA

```
/clear
Contexto: repositório bks-motor-sdk, trabalho de 24/11 (canonize v20 e parecer de manutenibilidade) não commitado.
Leia: STATUS.md (cabeçalho) e a saída de `git status`.
NÃO faça: push; commit fora da lista do `git status`; trailer Co-Authored-By.
Produza: um commit em PT-BR descrevendo o CONTEXT v20, o ADR-055 e os três pareceres.
Ao concluir, mostre `git log -1 --stat` e aguarde instrução.
```

### T-01 — Responder as dúvidas em aberto

**Artefato:** ADR-056 em diante, um por dúvida, com as opções descartadas.
**Dúvidas:** (1) como a `source` declarada pela `spt` chega ao `BksError` (regra 67); (2) o código do erro
`Infrastructure` da causa do `Cancel` no cancelamento da chamada (ADR-055); (3) os nomes públicos sem regra
na FEAT — `BksEnvelopeSeed(Context, Code)`, `BksTransactionEnvelope<TOut>.Context`, `BksActionMessage.From(object)`.
**Checklist:** [ ] cada dúvida com ADR · [ ] nenhuma pergunta sem resposta no CONTEXT

```
/clear
Contexto: bks-motor-sdk, biblioteca .NET 10; três dúvidas abertas antes da 4b.
Leia: STATUS.md §O que trava; docs/canonical/CONTEXT.md §Perguntas em aberto; decisions/ADR-054.md e ADR-055.md; specs/features/FEAT-transacao-executor.md (regra 67 e tipos públicos).
Tarefa: apresentar cada dúvida como pergunta fechada, com opções e recomendação, uma por vez; gravar a resposta como ADR.
NÃO faça: alterar código; decidir pelo autor.
Produza: decisions/ADR-056..ADR-0NN.md.
Ao concluir, liste os ADRs gravados e aguarde instrução.
```

### T-02 — CONTEXT v21

**Checklist:** [ ] v20 em `docs/history/` · [ ] perguntas em aberto vazia

```
/clear
Contexto: bks-motor-sdk; os ADRs de T-01 respondem as perguntas abertas do CONTEXT v20.
Rode /bks:canonize. Leia os ADRs a partir do 055 e docs/canonical/CONTEXT.md.
NÃO faça: reescrever seções sem mudança.
Produza: CONTEXT v21, com a v20 em docs/history/.
Ao concluir, mostre "O que mudou desde v20" e aguarde instrução.
```

### T-03 — PRD v13

**Checklist:** [ ] recorte em FEATs com a 4a concluída · [ ] ADR-055 citado

```
/clear
Contexto: bks-motor-sdk; CONTEXT v21 consolidado.
Rode /bks:prd sobre docs/canonical/CONTEXT.md.
NÃO faça: mudar o recorte em FEATs sem ADR.
Produza: docs/canonical/PRD-bks-motor-sdk.md v13; a v12 vai para docs/history/.
Ao concluir, mostre a tabela "O recorte em FEATs" e aguarde instrução.
```

### T-04 — Parecer de base com o repertório 1.0.0

**Checklist:** [ ] três HTMLs novos · [ ] comparação com 24/11 em cada um

```
/clear
Contexto: bks-motor-sdk. O kit ganhou em 27/11 o repertório BKS 1.0.0 como régua do pleno (prj-bks-kit, commit 018e817).
Leia: prj-bks-kit/skills/bks-maintainability-review/references/repertorio-bks.md; outputs/maintainability/*.html de 24/11.
Rode /bks:maintainability sobre o HEAD, três aplicações.
NÃO faça: corrigir código; sobrescrever os pareceres de 24/11.
Produza: três pareceres novos datados, com comparação contra 24/11 e os itens do repertório que o código fere.
Ao concluir, mostre a tabela de notas antes × depois e aguarde instrução.
```

### T-05 — Backlog de melhoria

**Artefato:** `outputs/maintainability/backlog-1.0.0.md`.
**Checklist:** [ ] `CompleteExecution`, `SchemaReader` síncrono e `bool` de modo classificados · [ ] aprovado pelo autor

```
/clear
Contexto: bks-motor-sdk; pareceres novos de T-04 em outputs/maintainability/.
Leia: os pareceres mais recentes; PRD §9 Plano de entrega.
Tarefa: classificar cada ação dos planos em "antes da 4b", "F5" ou "fora", com motivo. Entra antes da 4b o que toca código que 4b, 4c ou 4d vão mudar.
NÃO faça: especificar tasks; alterar código.
Produza: outputs/maintainability/backlog-1.0.0.md.
Ao concluir, mostre a tabela e aguarde aprovação.
```

### T-06 — Divergências kit × motor

**Checklist:** [ ] cada divergência cita o ADR de origem

```
/clear
Contexto: o CONTEXT do bks-motor-sdk, em § Divergências com skills, lista onde as skills do kit contradizem o motor.
Leia: essa seção; prj-bks-kit/skills/bks-dotnet-solutions/SKILL.md (regras 14, 16 e 17); a skill nqsdk.
NÃO faça: editar skills nesta task.
Produza: outputs/run/divergencias-kit.md — regra, texto atual, texto proposto, ADR de origem.
Ao concluir, mostre a tabela e aguarde instrução.
```

### T-07 — Atualizar as skills no kit

**Checklist:** [ ] branch no `prj-bks-kit` com as mudanças aprovadas · [ ] versão do plugin incrementada

```
/clear
Contexto: divergências aprovadas em bks-motor-sdk/outputs/run/divergencias-kit.md.
Leia: esse arquivo e as skills citadas nele.
NÃO faça: commit na main do kit; mudar regra não listada.
Produza: branch no prj-bks-kit com as regras alteradas e a versão incrementada.
Ao concluir, mostre o diff e aguarde instrução.
```

### T-08 — Spec da emenda da 4a

**Checklist:** [ ] M01–M04 e regra 67 com cenário no TEST · [ ] extração da `[20]` do `CompleteExecution` fora da emenda: o backlog aprovado (C11) a põe junto da 4b, decisão do autor em 2026-12-01

```
/clear
Contexto: bks-motor-sdk. A 4a está concluída, mas tem três divergências com os ADRs 054 e 055, a regra 67 e refatorações aprovadas em outputs/maintainability/backlog-1.0.0.md.
Leia: STATUS.md §Três correções da 4a; os ADRs de T-01; backlog-1.0.0.md (coluna "antes da 4b"); specs/features/FEAT-transacao-executor.md.
Rode /bks:spec como emenda da FEAT da 4a.
NÃO faça: escopo da 4b; mudança de superfície além do que os ADRs aprovam.
Produza: FEAT emendada, TEST com os cenários novos e specs/tasks/INDEX-correcoes-4a.md.
Ao concluir, mostre o índice e aguarde aprovação.
```

### T-09 — LOOP da emenda

**Checklist:** [ ] 0 avisos, 0 falhas · [ ] superfície aprovada verde com `Application` · [ ] ARCHITECTURE com salto a salto conferido

```
/clear
Contexto: bks-motor-sdk; emenda da 4a aprovada em specs/tasks/INDEX-correcoes-4a.md.
Rode /bks:loop task a task, na ordem do índice. Docker no ar.
NÃO faça: avançar com suíte vermelha fora do RED previsto; adicionar pacote NuGet sem aprovação; comentário acima de 5 linhas.
Produza: TASKs concluídas, `dotnet build` limpo, `dotnet test` verde, README e ARCHITECTURE atualizados.
Ao concluir cada TASK, mostre build e test e aguarde instrução.
```

### T-10 a T-15 — Fase D

Mesmo molde: `/bks:spec` → aprovação → `/bks:loop`.

| Task | FEAT | Escopo (PRD v13 §9) | Cenários |
|---|---|---|---|
| T-10/T-11 | 4b | `[20]` completa, estado da chave, replay sem marca, execução em andamento, cache só lido crítico/não crítico, suíte de conformidade, cache em memória do sample | 3, 16 |
| T-12/T-13 | 4c | modo pendente, duas decisões, reidratação, decisão repetida, estorno, recuperação com cabeçalho, linha de log sem chave, códigos sem número | 4, 5, 8, 13, 18 |
| T-14 | 4d | `[10]`, `[50]` crítica/não crítica com bases tipadas, avaliação, efeito depois da `spt` | 1 completo, 10, 11, 12 |
| T-15 | telemetria | spans internos, métricas nas Semantic Conventions, tenant no recurso, lista de nomes | 14 |

**Checklist de cada uma:** [ ] cenários do PRD no TEST · [ ] build limpo e suíte verde · [ ] nenhum método acima de 30 linhas sem justificativa · [ ] 7 saltos ou menos · [ ] README e ARCHITECTURE · [ ] `/bks:save`

```
/clear
Contexto: bks-motor-sdk, biblioteca .NET 10 de execução de transação TXC; a FEAT anterior está concluída e a suíte verde.
Leia: docs/canonical/PRD-bks-motor-sdk.md (§9 e requisitos de {FEAT}); docs/canonical/CONTEXT.md; app/dotnet/ARCHITECTURE.md; prj-bks-kit/skills/bks-maintainability-review/references/repertorio-bks.md.
Rode /bks:spec para a {FEAT}: {escopo}.
NÃO faça: escopo de outra FEAT; mudança de superfície fora da lista aprovada; código.
Produza: specs/features/FEAT-{nome}.md, specs/tests/TEST-{nome}.md, specs/tasks/INDEX-{nome}.md.
Ao concluir, mostre o índice e aguarde aprovação.
```

O LOOP usa o prompt de T-09 com o índice da FEAT.

### T-16 — Revisão independente

**Artefato:** `outputs/run/revisao-1.0.0.md`.
**Checklist:** [ ] todo achado com arquivo:linha · [ ] dois revisores em invocações separadas

```
/clear
Contexto: bks-motor-sdk com as FEATs 4a a telemetria concluídas.
Leia: app/dotnet/ARCHITECTURE.md; repertorio-bks.md; outputs/maintainability/backlog-1.0.0.md (coluna F5).
Tarefa: revisão independente, só leitura, por dois revisores separados (segurança e conformidade; legibilidade e correção).
NÃO faça: corrigir; repetir achado do backlog sem indicar.
Produza: outputs/run/revisao-1.0.0.md.
Ao concluir, mostre o resumo por severidade e aguarde instrução.
```

### T-17 — Refatoração

LOOP sobre os achados aprovados de T-16 e a coluna F5 do backlog, com teste de regressão antes de cada extração. Prompt de T-09 com `outputs/run/revisao-1.0.0.md` como índice.
**Checklist:** [ ] achados aprovados fechados ou com motivo · [ ] suíte verde

### T-18 — Publicação

Três guardas do release, `dotnet pack` do `Bks.Engine` 1.0.0, arquivo de scripts com `migrations/`, `.gitlab-ci.yml` (tag → pack → registry → anexo).
**Checklist:** [x] `pack` local gera o `.nupkg` · [x] pipeline em lint ou dry-run · [x] nada publicado sem aval

### T-19 — Pacote documental

Guia de uso, guia de debug, changelog, treinamento com exercícios sobre o sample; provider e exportador de trace no sample (pacote NuGet listado para aprovação).
**Checklist:** [x] cada documento conferido contra o código (R118) · [x] o sample mostra o trace

### T-20 — Diagrama e ARCH

`archify` em HTML autocontido e `outputs/ARCH-bks-motor-sdk.md`.
**Checklist:** [x] HTML abre sozinho · [x] ARCH cita o diagrama · [x] `brain/engineering/` com o padrão de construção

### T-21 — Avaliação final

**Checklist:** [ ] três notas em 85 ou mais · [x] fundamentação nova (saiu a v3)

**Resultado (2026-12-14):** motor 82,0, API de exemplo 74,5, SQL 77,0, todos na faixa Bom e sem premissa violada.
A fundamentação saiu como v3, porque a v2 já existia. As ações que fecham a diferença estão nos backlogs
de 2026-12-14 em `outputs/maintainability/`; critério em `docs/prompts/prompt-maintainability-2026-12-14.md`.
Em 2026-12-15 o autor aceitou fechar abaixo da meta pelo caminho mínimo: só o cancelamento na abertura da
sessão foi corrigido (`143f788`); o resto vai para uma 1.0.x.

```
/clear
Contexto: bks-motor-sdk pronto para o 1.0.0; meta NF35: parecer de 85 ou mais.
Rode /bks:maintainability sobre o HEAD, três aplicações, com o repertório 1.0.0, comparando com T-04.
NÃO faça: corrigir código nesta task.
Produza: pareceres finais em outputs/maintainability/ e fundamentação v2 em outputs/references/.
Ao concluir, mostre as notas; abaixo de 85, liste as ações que fecham a diferença e aguarde instrução.
```

### T-22 — Fechamento

`/bks:save`, STATUS e JOURNAL, tag `v1.0.0` preparada. Push da tag e publicação no registry só com aval explícito.

**Resultado (2026-12-15):** tag anotada `v1.0.0` criada localmente sobre o commit de fechamento, sem push.
Build `0 Aviso(s)` · `0 Erro(s)`; suíte `total: 1095` · `falhou: 0` · `ignorados: 0`.

### T-23 — Confronto dos artigos

**Artefato:** `workbench/artigos/artigo-txc/confronto-1.0.0.md`.
**Checklist:** [ ] toda seção técnica das duas partes coberta

```
/clear
Contexto: série TXC em duas partes para o LinkedIn, escrita em 23/11 com o motor em construção; o motor agora está no 1.0.0.
Leia: workbench/artigos/artigo-txc/parte-1/parte-1.md e parte-2/parte-2.md; bks-motor-sdk/app/dotnet/README.md e ARCHITECTURE.md; README da API de exemplo.
NÃO faça: editar os artigos; mudar tom ou tese.
Produza: confronto-1.0.0.md — afirmação, trecho, estado (confere | desatualizada | falsa), correção.
Ao concluir, mostre a contagem por estado e aguarde instrução.
```

### T-24 e T-25 — Revisão final das partes

**Checklist:** [ ] nenhuma linha do confronto aberta · [ ] PT-BR com acentuação · [ ] imagens batem com o texto

```
/clear
Contexto: artigo TXC parte {N}; correções aprovadas em confronto-1.0.0.md.
Leia: parte-{N}/parte-{N}.md; confronto-1.0.0.md (linhas da parte {N}).
Use a skill bks-writing.
NÃO faça: mencionar IA na autoria; mexer na tese ou na história pessoal; nome de cliente ou empregador.
Produza: parte-{N}.md revisado (na parte 2, também imagens e serie-txc.html regerados pelo build_pack.py).
Ao concluir, mostre o diff por seção e aguarde instrução.
```

### T-26 — Versão de publicação

Texto final em `knowledge/raw/autorais/`, `artigo-txc.md` com status `publicado-pronto` e título definitivo. A postagem no LinkedIn é do autor.
**Checklist:** [ ] partes e imagens em `knowledge/raw/autorais/` · [ ] repositório citado acessível ou link trocado

---

## §5 Estado de execução

| Task | Status | Concluída em | Observações |
|---|---|---|---|
| T-00 | CONCLUÍDA | 2026-12-01 | commit 23d1ffc |
| T-01 | CONCLUÍDA | 2026-12-01 | ADR-056, 057 e 058 |
| T-02 | CONCLUÍDA | 2026-12-01 | CONTEXT v21, sem pergunta em aberto |
| T-03 | CONCLUÍDA | 2026-12-01 | PRD v13 sobre o CONTEXT v21; RN49 novo |
| T-04 | CONCLUÍDA | 2026-12-01 | 58,5 · 65,0 · 64,5; fundamentação v2 |
| T-05 | CONCLUÍDA | 2026-12-01 | backlog aprovado; ADR-059 e ADR-060 |
| T-06 | CONCLUÍDA | 2026-12-01 | outputs/run/divergencias-kit.md; escopo da T-07 com o autor |
| T-07 | CONCLUÍDA | 2026-12-01 | kit 1.3.0 (`077b427`), harness `24dafd9`, plugin bks 1.3.0; nqsdk à parte |
| T-08 | CONCLUÍDA | 2026-12-02 | emenda da 4a especificada |
| T-09 | CONCLUÍDA | 2026-12-02 | emenda da 4a entregue |
| T-10 | CONCLUÍDA | 2026-12-03 | 4b especificada |
| T-11 | CONCLUÍDA | 2026-12-03 | 4b entregue |
| T-12 | CONCLUÍDA | 2026-12-07 | 4c-1 e 4c-2 especificadas |
| T-13 | CONCLUÍDA | 2026-12-07 | 4c-1 em 2026-12-03, 4c-2 em 2026-12-07 |
| T-14 | CONCLUÍDA | 2026-12-11 | 4d; correção f01428e em 2026-12-13 |
| T-15 | CONCLUÍDA | 2026-12-14 | telemetria, commit 3406b0b; CONTEXT v29 |
| T-16 | CONCLUÍDA | 2026-12-14 | outputs/run/revisao-1.0.0.md: 2 bloqueantes, 9 importantes, 16 sugestões |
| T-17 | CONCLUÍDA | 2026-12-14 | 15 achados e o A13 corrigidos; suíte 1086 |
| T-18 | CONCLUÍDA | 2026-12-14 | pack 1.0.0 local, arquivo de scripts, .gitlab-ci.yml ensaiado sem publicar; pg_temp fixado; suíte 1090 |
| T-19 | CONCLUÍDA | 2026-12-14 | README no roteiro, DEBUG, CHANGELOG, treinamento em 9 módulos de até 1 h; a API enriquece o trace sem pacote novo |
| T-20 | CONCLUÍDA | 2026-12-14 | diagramas de arquitetura e de sequência em HTML autocontido; ARCH de entrada; padrão de construção em brain/engineering/ |
| T-21 | PENDENTE | — | — |
| T-22 | PENDENTE | — | — |
| T-23 | PENDENTE | — | — |
| T-24 | PENDENTE | — | — |
| T-25 | PENDENTE | — | — |
| T-26 | PENDENTE | — | — |

<!-- /bks-escrita -->

---

## §6 Como retomar

```
Leia planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md.
Identifique a primeira task com status PENDENTE na tabela §5.
Execute /clear e cole o "Prompt de início" dessa task.
Aguarde instrução após concluir cada artefato.
```
