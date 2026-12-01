# STATUS (estado do projeto) — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-12-01, o plano de fechamento do 1.0.0, os ADR-056 a 058, o CONTEXT v21 sem
> pergunta em aberto e o PRD v13; próximo passo, o parecer de base (T-04)

---

## Em uma frase

**O motor conduz a transação inteira no PostgreSQL, com compensação, e a suíte está toda verde.** A base
chama o `Cancel` quando algo falha depois do `Execute`, confere a saída contra o `output_schema` e recusa a
corrida na mesma chave com `40008`. O trace mostra a transação por etapa, com um span por chamada de
`spt`. O caminho da sessão ao runner tem 6 métodos do motor, documentado salto a salto no
`ARCHITECTURE.md`, e nenhum método do runner ou do batimento passa de 30 linhas. A API de exemplo tem as
seis transações dos três domínios, com o `sql/` delas provado pela suíte. A TASK-087 validou a execução de ponta a ponta, e a 4a está concluída.

---

## Fase atual

**Implementação da 4a, `FEAT-transacao-executor`: TASKs 059 a 087, todas as 29 concluídas.** Verificações de
2026-11-23 e 2026-11-24, com o Docker no ar:

```
depois da TASK-073:
dotnet test Bks.Engine.slnx → total: 406 · falhou: 20 · ignorados: 0  (18 do adaptador e os 2 do cenário 58)

depois da TASK-074:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 406 · falhou: 2 · ignorados: 0  (o segundo bloco do cenário 58)

com o kit da TASK-075, ainda sem os testes dela:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 406 · falhou: 2 · ignorados: 0

depois da TASK-075, em 2026-11-24:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 432 · falhou: 3 · ignorados: 0  (os 2 do cenário 58 e o cenário 19)

depois da TASK-076, com o cenário 19 mudado no TEST:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 432 · falhou: 2 · ignorados: 0  (os 2 do cenário 58)

depois da TASK-077:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 444 · falhou: 13 · ignorados: 0  (os 2 do cenário 58 e 11 dos 12 novos)

depois da TASK-078:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 444 · falhou: 0 · ignorados: 0

depois da TASK-079:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 448 · falhou: 3 · ignorados: 0  (os 2 de spans do cenário 50 e a guarda de superfície aprovada)

depois da TASK-080:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 448 · falhou: 0 · ignorados: 0

depois da TASK-081:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 454 · falhou: 3 · ignorados: 0  (os saltos e a seção do cenário 48, e o teto do 49)

depois da TASK-082:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 454 · falhou: 0 · ignorados: 0

depois da TASK-083:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 458 · falhou: 4 · ignorados: 0  (cenários 51 e 66 e a borda E17: a sql/ da API de exemplo não existe)

depois da TASK-084:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 458 · falhou: 0 · ignorados: 0
```

As TASKs 061, 066 e 069 passaram na segunda tentativa do LOOP-4, a 074 na terceira, e as demais na
primeira; as tentativas falhas estão em `sessions/2026-11-23-loop.md`.

| Peça | Estado |
|---|---|
| CONTEXT | **v21**, rascunho, de 2026-12-01; absorve os `ADR-056` a `058`; nenhuma pergunta em aberto |
| Plano de fechamento | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md`, 27 tarefas em seis fases; T-00 a T-03 concluídas |
| PRD (documento de requisitos do produto) | **v13**, rascunho, de 2026-12-01, sobre o CONTEXT v21; o recorte em FEATs da v12, com a 4a concluída e a emenda dela antes da 4b |
| FEAT das guardas | **concluída**: TASKs 001 a 028 |
| FEAT de composição e sessão | **concluída**: TASKs 029 a 042 |
| FEAT de esquema SQL | **concluída**: TASKs 043 a 058; as mudanças da 4a entraram pelas TASKs 059 e 060 |
| FEAT 4a, executor e caminho feliz | **concluída em 2026-11-24**: TASKs 059 a 087; o `TEST` mudou o cenário 19 em 2026-11-24; índice em `specs/tasks/INDEX-transacao-executor.md` |
| FEATs 4b, 4c e 4d | a especificar; a 4c herda o modo pendente que exige log e o estorno de linha de log sem chave |
| FEATs de telemetria e de publicação e documentação | a especificar |

---

## O que trava

### Revisão do canônico e do PRD

O CONTEXT v21 e o PRD v13 estão em rascunho, à espera da revisão do autor antes do `/bks:spec` da emenda
da 4a.

### A emenda da 4a, antes da 4b

A 4a entregou cinco pontos diferentes do que o autor decidiu, todos já com decisão fechada:

- a exceção do executor do consumidor depois do `Execute` commitado não compensa; o `ADR-054` item 3
  manda compensar;
- a causa do `Cancel` no cancelamento da chamada é o `Business` padrão; o `ADR-057` fixa o `50203`;
- a recusa da aplicação sai com a origem `Engine`; o `ADR-055` cria a origem `Application`, valor novo
  do `BksErrorOrigin`, que muda a superfície pública;
- o erro da `spt` sai com a fonte do tradutor; o `ADR-056` dá ao `BksError` um construtor `internal` que
  recebe o `source` declarado, e a regra 67 ganha teste;
- `BksActionMessage.From(object)` vira `From<T>(T body)`, e a FEAT passa a fixar `BksEnvelopeSeed` e o
  `Context` do envelope, pelo `ADR-058`.

Entram numa emenda da FEAT da 4a, com `TEST` e TASKs, nas tarefas T-08 e T-09 do plano. O parecer de
manutenibilidade do componente confirmou os quatro primeiros no código, como os achados M01 a M04.

### Parecer de manutenibilidade: as três aplicações em Atenção

O primeiro `/bks:maintainability`, de 2026-11-24 sobre o `df61e50`, deu:

| Aplicação | Nota | Faixa | Confiança | Projeção do plano |
|---|---|---|---|---|
| `bks-engine`, componente | 61,0 | Atenção | Média | 85,5 com as ações 1 a 7 |
| `bks-engine-sample-api`, API | 69,5 | Atenção | Alta | 87,0 |
| `bks-sql`, scripts SQL | 64,5 | Atenção | Alta | 84,0 |

A meta do release é 85 ou mais. Os achados mais graves fora das três correções:
- no componente, o `SchemaReader` bloqueia com `GetAwaiter().GetResult()` no caminho da requisição;
  há `bool` de modo em assinatura, contra o critério G11; e o `CompleteExecution` concentra nove
  responsabilidades, onde a 4b vai entrar;
- na API de exemplo, o `TValidation` chega sempre nulo aos executores, as consultas recusam com `RETURN`
  e não com a exceção que o template manda, e cada `spt` repete de 75% a 85% do template;
- no SQL, o `Cancel` da `spt` de estorno de exemplo grava `60999` na chave em vez do erro do motor; nenhum
  teste confere as cópias do template; e o `verify.sql` confere só nomes.

Os pareceres estão em `outputs/maintainability/`, e a fundamentação v1, em `outputs/references/`. O plano de
cada parecer, ordenado por ganho ÷ esforço, é a fonte das tasks de melhoria; nenhuma foi especificada ainda.

### Skills desatualizadas, fora do repositório

O CONTEXT v21, em § Divergências com skills, registra dois aprendizados para quem mantém as skills: a
`nqsdk` descreve a 2.x do NQuantic e não tem o 4.0.0; a `bks-dotnet-solutions` precisa mudar as regras
14, 16 e 17 do modo TXC para o executor único, a chave opcional e a regra na `spt`. As tarefas T-06 e
T-07 do plano levam as mudanças ao `prj-bks-kit`. Não bloqueia nada aqui.

### Docker para a suíte SQL

Os testes de `Sql/` sobem `postgres:18-alpine` pelo Testcontainers. Sem o Docker Desktop no ar, 70
testes caem com `DockerUnavailableException`, e o G2 do LOOP-4 não tem como ser verificado.

### Harvest pendente

O projeto tem ADR ou caso mais novo que o último `/bkhar:harvest`, segundo o `harvest.py stale` de
2026-11-17. Não bloqueia nada.

### Hook de documentação do kit

O `dod_docs.py` do kit bks procura README e ARCHITECTURE pelo nome no `git status --porcelain`. Uma pasta
inteira fora do git aparece como uma linha só, e o hook bloqueia por engano. A correção no kit é
`git status --porcelain -uall`; fica para quem mantém o kit.

### Hooks de escrita e de segredo

O guarda de escrita toma o diretório atual da sessão como raiz do projeto. Com a sessão em `app/dotnet/`
ou em `specs/`, ele recusa a escrita fora dali. Rodar com caminho absoluto, sem `cd`, evita o bloqueio.
O guarda de segredo recusa comandos de shell que contêm um ponto seguido de `Key`, porque lê isso como
extensão de arquivo de chave. Para passar código assim, use um script num arquivo.

### Artefatos do release — sem decisão pendente

- códigos de erro: recusas de decisão, `[50]` crítica, cache crítico, `rehydrate` nulo, modo pendente
  sem log;
- recuperação e estorno da linha de log sem chave, na 4c;
- lista completa dos nomes de telemetria nas Semantic Conventions, com os da sessão, hoje internos;
- suíte de conformidade do cache e o cache em memória da API de exemplo;
- pipeline de publicação: tag, `pack`, registro e anexo dos scripts.

---

## Próximo passo

O caminho até o 1.0.0 está em `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md`, § 5, com o prompt
de cada tarefa em § 4.

1. **T-04, parecer de base** com o repertório BKS 1.0.0 do kit sobre o HEAD. Pode correr junto com a
   **T-06**, a tabela das divergências entre o kit e o motor.
2. **T-05**: o backlog de melhoria, que separa o que entra antes da 4b do que fica para o F5.
3. **T-08 e T-09**: a emenda da 4a especificada e implementada pelo LOOP-4.
4. **T-10 a T-15**: as FEATs 4b, 4c, 4d e a de telemetria. Só com elas, a revisão, a publicação e a
   avaliação final de 85 ou mais, sai o 1.0.0.

**Depois do 1.0.0:** SQL Server, como minor, pelos `ADR-035` e `ADR-041`.

**Git:** o canonize da v20, o `ADR-055` e os pareceres de 24/11 estão no commit `23d1ffc`. Os `ADR-056` a
`058`, as marcas nos `ADR-009` e `055`, o CONTEXT v21, o PRD v13 e o plano estão no diretório de trabalho, sem commit.
Nada foi enviado ao `origin`, que segue vazio. O branch local é `master`. O `outputs/run/status-canvas.md`,
um espelho gerado e desatualizado do STATUS, segue sem rastreio, à espera de decisão do autor.

---

## Decisões desta sessão

| Decisão | Onde ficou |
|---|---|
| O erro da `spt` leva o `source` que ela declarou, por um construtor `internal` do `BksError`; o público não muda | `decisions/ADR-056.md`; marca no `ADR-009` |
| A causa do `Cancel` no cancelamento da chamada é `Infrastructure` `50203`, origem `Engine` | `decisions/ADR-057.md`; marca no `ADR-055` |
| `BksEnvelopeSeed(Context, Code)` e `BksTransactionEnvelope<TOut>.Context` ficam; `BksActionMessage.From(object)` vira `From<T>(T body)` | `decisions/ADR-058.md` |
| O fechamento do 1.0.0 e a série TXC seguem um plano de 27 tarefas, de T-00 a T-26 | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md` |

As decisões de implementação da 4a, registradas aqui até 2026-11-24, estão na tabela desta seção no
`STATUS.md` do commit `23d1ffc`; as que dão forma ao código estão também no `app/dotnet/ARCHITECTURE.md`.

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
| ADR-009 | erro — **parcialmente superseded pelo ADR-017; ajustado pelos ADR-055 e 056** |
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
| **`ADR-055`** | **a causa do cancelamento é `Infrastructure`, e o erro da aplicação tem origem `Application`** — completado pelo `ADR-057` |
| `ADR-056` | o erro da `spt` leva a fonte que ela declarou, por um construtor interno |
| `ADR-057` | o cancelamento da chamada tem o código `50203` |
| `ADR-058` | os nomes públicos da mensagem e da semente ficam; o `From` passa a ser genérico |

---

## Onde estão as coisas

| O que | Onde |
|---|---|
| **Contexto consolidado** | `docs/canonical/CONTEXT.md` — **v21, rascunho**, em dia; critério em `docs/prompts/prompt-canonize-2026-12-01.md` |
| Plano de fechamento | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md` |
| PRD | `docs/canonical/PRD-bks-motor-sdk.md` — **v13, rascunho**, sobre o CONTEXT v21 |
| Versões anteriores | `docs/history/` — CONTEXT v1 a v20, PRD v1 e v3 a v11, FEATs de guardas v1 |
| Specs | `specs/features/FEAT-guardas-de-arquitetura.md` e `specs/features/FEAT-composicao-e-sessao.md` — **concluídas**; os dois `TEST` aprovados. `specs/features/FEAT-esquema-sql.md` — **concluída**; o `TEST` aprovado, com 21 cenários e 14 bordas |
| Documentos normativos | `docs/canonical/PACOTES.md` (sem o cache distribuído; DI, `Npgsql` e `Testcontainers.PostgreSql` com versão) e `docs/canonical/VOCABULARIO.md` (34 tipos, 28 `entregue`) |
| Código | `app/dotnet/` — solution, API de exemplo em `samples/Bks.Engine.Sample.Api/`, `Bks.Engine` com a composição em `Hosting/` e `Diagnostics/`, o resultado em `Sessions/Results/`, a sessão em `Sessions/`, as portas em `Extensibility/`, a abertura em `Internal/Session/`, as portas internas em `Internal/Ports/` e a política do PostgreSQL em `Internal/Database/PostgreSql/`, e `Internal/` no layout do 3.0.0; `Bks.Engine.Tests` com o leitor de documentos, as guardas de pureza de domínio, fronteira de transporte, pureza de porta, superfície pública, baseline de pacotes, orçamento de comentário e vocabulário |
| Scripts SQL | `app/sql/postgresql/` — `tables/`, `functions/`, `procedures/`, `version/`, `verify/`, `templates/`, `samples/` e `migrations/` vazia; o roteiro em `app/sql/README.md` |
| Tasks | `specs/tasks/TASK-001` a `TASK-087` — concluídas da 4a pendentes; índice em `INDEX-transacao-executor.md` |
| Decisões | `decisions/ADR-001.md` a `ADR-058.md` |
| Material bruto | `docs/input/notas/` — doze notas; `ADOCAO-NQUANTIC-V3-2.md` é a quarta colheita |
| Auditoria da consolidação | `docs/prompts/prompt-canonize-2026-12-01.md` |
| Pareceres de manutenibilidade | `outputs/maintainability/`, de 2026-11-24; critério em `docs/prompts/prompt-maintainability-2026-11-24.md`, e os scripts de medição em `docs/prompts/maintainability-tools/` |
| Fundamentação | `outputs/references/bks-motor-sdk_fundamentacao_v1_2026-11-24.html` e o catálogo JSON ao lado |
| Motor de referência | `X:/2brains/repos/w3/nquantic` — colhido até o motor 4.0.0 (tag `v4.0.0`, `3177b08`), as decisões 078 a 114, 122 e 123 do NQuantic e o parecer de 2026-11-08 |

---

## Nota sobre acentuação

Os ADRs de 001 a 007 e o `JOURNAL.md` até 2026-09-08 estão sem acentuação. O material de 2026-09-09
em diante segue a grafia correta. Converter o material antigo é decisão do autor.
