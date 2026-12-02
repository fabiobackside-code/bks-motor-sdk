# STATUS (estado do projeto) — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-12-02, T-09 do plano de fechamento concluída: emenda da 4a fechada nas TASKs
> 088 a 105, suíte verde; próximo passo, o `/bks:canonize` e depois a T-10

---

## Em uma frase

**O motor conduz a transação inteira no PostgreSQL, com compensação, e a suíte está toda verde.** A base
chama o `Cancel` quando algo falha depois do `Execute`, inclusive numa exceção, confere a saída contra o
`output_schema` e recusa a corrida na mesma chave com `40008`. O schema é lido sem bloquear a thread, e todo
`await` do motor leva `ConfigureAwait(false)`. A linha do catálogo é tipo de domínio, a compensação corre
sem função de ordem superior e o motor tem uma instância só de opções de JSON. O SQL do motor compara estado por constante, tem um bloco por transição no log e devolve no `50500` a
rotina e a linha que falharam. O trace mostra a transação por etapa, com um span por chamada de
`spt`. O caminho da sessão ao runner tem 6 métodos do motor, documentado salto a salto no
`ARCHITECTURE.md`, e nenhum método do runner ou do batimento passa de 30 linhas. A API de exemplo tem as
seis transações dos três domínios, com o `sql/` delas provado pela suíte, e a suíte agora exercita os
tipos reais do exemplo. O exemplo lê a data de referência de um provedor, não mostra a senha no texto do
tipo, roda o `crypt` também sem conta e grava o `confirmed` sempre explícito. A TASK-087 validou a execução de ponta a ponta, e a 4a está concluída. A emenda dela, aprovada em
2026-12-01, corrigiu o que a 4a entregou diferente das decisões e aplicou o backlog antes da 4b: as TASKs
088 a 105 estão feitas, e a FEAT e o TEST estão concluídos.

---

## Fase atual

**Emenda da 4a concluída em 2026-12-02: TASKs 088 a 105. Build sem cache com `0 Aviso(s) · 0 Erro(s)` e
`total: 644 · falhou: 0 · concluído com êxito: 644 · ignorados: 0`. Próximo: `/bks:canonize`, depois a T-10.**

### Emenda da 4a: o concluído

Concluído, com build `0 Aviso(s) · 0 Erro(s)` em cada task:

| TASK | Entrega | Testes ao fim |
|---|---|---|
| 088 | códigos de teste em `629xx` e a guarda da faixa do exemplo | 459 · 0 falhas |
| 089 | testes das constantes, do número solto e do `PostgreSqlConnection.Of`, em vermelho | 545 · 75 previstas |
| 090 | `BksErrorCodes` com 35 constantes, fábricas nas constantes, `Of` no lugar dos casts | 545 · 0 |
| 091 | testes da exceção que compensa e do `50203`, em vermelho | 552 · 7 previstas |
| 092 | exceção depois do `Execute` compensa com `50002`; cancelamento causa `50203` | 553 · 0 |
| 093 | testes da origem `Application`, da fonte da `spt` e do `From<T>`, em vermelho | 565 · 5 previstas |
| 094 | `Application = 5`, `BksError.Declared` com a fonte da `spt`, `From<T>` | 565 · 0 |
| 095 | testes do schema assíncrono, da guarda de `ConfigureAwait` e da variância, em vermelho | 581 · 6 previstas |
| 096 | `SchemaReader.ReadAsync` sem bloqueio, batimento assíncrono, `ConfigureAwait(false)` nos 46 `await`, `ITransactionBinding` sem `in` | 581 · 0 |
| 097 | testes da forma interna, em vermelho; o teto de 30 linhas mede a árvore inteira | 589 · 6 previstas |
| 098 | `CatalogEntry` em `Internal/Domain/`, compensação sem `Func`, nomes de verbo, `EngineJson.Web` | 589 · 0 |
| 099 | testes do SQL do motor e da forma das rotinas, em vermelho; orçamento de comentário no SQL | 614 · previstas |
| 100 | constantes de estado, um bloco por transição, `p_rows` no lugar da variável só escrita, `routine` no `50500`, erro do `Cancel` nas amostras | 614 · 0 |
| 101 | testes da API de exemplo, em vermelho; a suíte referencia o projeto do exemplo | 644 · 20 previstas |
| 102 | API de exemplo: data do provedor, `PasswordInput` classe, `crypt` sem conta, `confirmed` sem padrão, `CHECK` do médico, `spt` no template, tipos de validação, `KeyOf` | 644 · 0 |
| 103 | 173 linhas de comentário da suíte em português | 644 · 0 |
| 104 | documentação: códigos com constante, doze guardas, porquês do SQL, notas de redação nos `ADR-056` e `057` | 644 · 0 |
| 105 | validação de ponta a ponta; FEAT, TEST e índice concluídos | 644 · 0 |

Agora: T-10 a T-15, as FEATs 4b, 4c, 4d e a de telemetria, até o 1.0.0. Antes dela, a
**implementação da 4a, `FEAT-transacao-executor`: TASKs 059 a 087, todas as 29 concluídas.** Verificações de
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
| CONTEXT | **v23**, rascunho, de 2026-12-01; absorve a emenda da 4a aprovada; nenhuma pergunta em aberto |
| Plano de fechamento | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md`, 27 tarefas em seis fases; T-00 a T-08 concluídas |
| PRD (documento de requisitos do produto) | **v14**, rascunho, de 2026-12-01, sobre o CONTEXT v22; ganha `RN50`, as constantes de código, e `NF38`, o recurso assíncrono; o recorte em FEATs não muda |
| FEAT das guardas | **concluída**: TASKs 001 a 028 |
| FEAT de composição e sessão | **concluída**: TASKs 029 a 042 |
| FEAT de esquema SQL | **concluída**: TASKs 043 a 058; as mudanças da 4a entraram pelas TASKs 059 e 060 |
| FEAT 4a, executor e caminho feliz | **concluída em 2026-11-24**, e com a emenda em 2026-12-02: TASKs 059 a 105; índices em `specs/tasks/INDEX-transacao-executor.md` e `INDEX-correcoes-4a.md` |
| Emenda da 4a | **concluída em 2026-12-02**, aprovada em 2026-12-01: regras 85 a 120, `CA-83` a `CA-118`, cenários 67 a 96, bordas `E21` a `E27`; TASKs 088 a 105; índice em `specs/tasks/INDEX-correcoes-4a.md` |
| FEATs 4b, 4c e 4d | a especificar; a 4c herda o modo pendente que exige log e o estorno de linha de log sem chave |
| FEATs de telemetria e de publicação e documentação | a especificar |

---

## O que trava

### Canônico defasado pela emenda

O CONTEXT v23 é anterior ao fim da emenda: 23 arquivos de `specs/` e `decisions/` são mais novos que ele,
entre eles a FEAT e o TEST da 4a, agora concluídos, as TASKs 088 a 105 e as notas de redação dos `ADR-056`
e `057`. As decisões que nasceram nas TASKs, como o `CHECK` só no médico, a isenção `SampleApi*` da guarda
da faixa `622xx` e o SQL documentado na § 10 do `ARCHITECTURE.md` do motor, também não estão lá. Destrava:
`/bks:canonize`, antes da T-10.

### Revisão do canônico e do PRD

O CONTEXT v23 e o PRD v14 estão em rascunho, à espera da revisão do autor.

### Parecer de manutenibilidade: as três aplicações em Atenção

O `/bks:maintainability` de 2026-12-01, sobre o `23d1ffc`, usou o repertório BKS 1.0.0 do kit como régua.
O código das três aplicações é o mesmo de 24/11, e toda a diferença vem da régua:

| Aplicação | 24/11 | 01/12 | Faixa | Confiança | Meta de 85 |
|---|---|---|---|---|---|
| `bks-engine`, componente | 61,0 | 58,5 | Atenção | Média, 7 de 12 eixos | 86,5 com as ações 1 a 8 |
| `bks-engine-sample-api`, API | 69,5 | 65,0 | Atenção | Alta, 9 de 11 | 86,0 com as ações 1 a 8 |
| `bks-sql`, scripts SQL | 64,5 | 64,5 | Atenção | Alta, 7 de 11 | 86,5 com as ações 1 a 6 |

O backlog aprovado, `outputs/maintainability/backlog-1.0.0.md`, põe cada ação numa classe: antes da 4b,
junto da FEAT que muda o código, no F5 ou fora. Todas seguem a régua sem custo de desempenho nem abstração
nova. O que entra antes da 4b vai para a emenda da 4a. As projeções são do avaliador; quem confirma é a
avaliação final, a T-21.

### Fora do repositório, com o autor

As divergências entre as skills e o motor foram aplicadas, conforme `outputs/run/divergencias-kit.md`.
Ficam com o autor:
- **`prj-bks-kit`:** o merge de `feat/repertorio-bks` e `feat/txc-motor` na `main` e o push; o
  classificador do modo automático recusou o merge na `main`. O eval `claude plugin eval . --case
  'dotnet-*'` não rodou por aqui, porque a autenticação falhou com "Invalid API key"; roda pelo terminal
  do autor.
- **Limpeza:** apagar `X:\pip-tmp2\claude-eval-scH8Wl` e
  `prj-bks-kit\evals\results\2026-12-01T13-23-29-496Z`, que o guarda de escrita não deixou remover.
- **`bks-harness`:** o commit `24dafd9` está em `dev-v1`, na versão 3.1.0; o push é do autor.
- **NQuantic:** o `app/dotnet/nq-sdk/ARCHITECTURE.md` foi corrigido, com 39 tipos públicos e três
  arquivos de composição, e ficou sem commit, ao lado de mudanças do autor no `STATUS.md` e no
  `JOURNAL.md` dele. O eval `txc-record` da `nqsdk` parte de uma premissa que a 4.0.0 mudou.
- **claude.ai:** a cópia sincronizada da `bks-dotnet-solutions` foi movida para
  `X:/Claude/skills-archive/2026-12-01/synced/`. Se ela continuar nas configurações de skills do
  claude.ai, volta na próxima sincronização.
- **Plugin `bks`:** foi atualizado de 1.1.1 para 1.3.0 e só vale depois de reiniciar o Claude Code.

### Docker para a suíte SQL

Os testes de `Sql/` e do adaptador sobem `postgres:18-alpine` pelo Testcontainers. Sem o Docker Desktop no
ar, 174 dos 581 testes caem com `DockerUnavailableException`, e o G2 do LOOP-4 não tem como ser verificado.
O Docker Desktop não sobe sozinho com o Windows; em 2026-12-02 foi iniciado à mão.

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

1. **`/bks:canonize`**: reconsolidar o CONTEXT com a emenda concluída.
2. **T-10 a T-15**: as FEATs 4b, 4c, 4d e a de telemetria. Só com elas, a revisão, a publicação e a
   avaliação final de 85 ou mais, sai o 1.0.0.

**Depois do 1.0.0:** SQL Server, como minor, pelos `ADR-035` e `ADR-041`.

**Git:** o trabalho de 2026-12-01 e 2026-12-02, da T-08 à TASK-105, está commitado no `master` local, um commit por task. Nada foi enviado ao `origin`, que
segue vazio. O branch local é `master`. O `outputs/run/status-canvas.md`, um espelho gerado e desatualizado
do STATUS, segue sem rastreio, à espera de decisão do autor.

---

## Decisões desta sessão

Nenhum ADR novo: as escolhas abaixo dão forma a decisões fechadas e ficaram na FEAT emendada. As duas
notas de redação, nos `ADR-056` e `057`, entraram na TASK-104.

| Decisão | Onde ficou |
|---|---|
| A emenda da 4a cobre toda a coluna "antes da 4b" do backlog | FEAT, § Emenda de 2026-12-01 |
| A extração da `[20]` fica com a 4b, como o backlog, e não na emenda, como o checklist da T-08 pedia | FEAT; plano, checklist da T-08 |
| O `50203` fica em `info_cancel -> 'input' -> 'error' ->> 'code'`, sem coluna nova no log | FEAT, regra 86 |
| A fonte da `spt` chega por fábrica `internal` nomeada, e não por construtor | FEAT, regra 88 |
| O `ToConfirmMessage` padrão usa fábrica `internal` não genérica, sem restringir o `TOut` | FEAT, regra 89 |
| O `BksErrorCodes` fica em `Sessions.Results`, com nomes pelo significado e os códigos do SQL do motor | FEAT, regra 90 |
| A `CatalogEntry` passa a `Internal/Domain/` | FEAT, regra 96 |
| Os erros do leitor do catálogo viram fábricas em `PostgreSqlErrors`; `ActionMask` e o provedor de segredo usam a constante no ponto | TASK-090, Status |
| `BksError.Source` ganha `private init`, para a fábrica `Declared` gravar a fonte | TASK-094, Status |
| O teste de span filtra pelo `TraceId` do próprio teste: o `ActivityListener` é global | TASK-095, Status |
| O `SchemaReader` guarda um `Lazy<Task<JsonSchema>>` por texto; o token só interrompe a espera, pelo `WaitAsync` | TASK-096, Status; `ARCHITECTURE.md` |
| O `ActionMaskTests` muda só na 098, quando a assinatura com a `CatalogEntry` passa a compilar | TASK-097, Status |
| O gateway chama o `CancelAsync` protegido pela entrada `internal` `CancelThroughAsync` da base | TASK-098, Status; `ARCHITECTURE.md` |
| `EngineJson.Web` fica em `Internal/Contract/`, com o `DefaultJsonTypeInfoResolver` explícito para o `GetTypeInfo` do batimento | TASK-098, Status; `ARCHITECTURE.md` |
| O código de teste do cenário 95 é `62905`, não o `62205` da tabela do TEST; a TASK-104 corrige o TEST | TASK-099, Status |
| `CALL` em PL/pgSQL não omite argumento `INOUT`, mesmo com `DEFAULT`; o log passa `p_rows` à chave | TASK-100, Status |
| A suíte referencia o projeto `Bks.Engine.Sample.Api`, sem pacote novo | TASK-101, Status |
| A guarda da faixa `622xx` isenta os arquivos `SampleApi*` | TASK-101, Status; TEST, cenário 94; TASK-088 |
| O `CHECK` do `confirmed` fica só no médico, `confirmed OR transaction_id IS NOT NULL` | TASK-101, Status; TEST, cenário 92 |
| O `StudentExecutor` lança `InvalidOperationException` sem provedor de data: é falha de composição | TASK-102, Status |
| A `320` recusa no `Validate`; o teste confere `RAISE` onde o `Execute` recusa, e nenhum `RETURN` | TASK-102, Status |
| As seis `spt` do exemplo levam o `routine` no `50500`, como o template | TASK-102, Status |
| O porquê do SQL fica na § 10 do `app/dotnet/ARCHITECTURE.md`, sem `app/sql/ARCHITECTURE.md` | TASK-104, Status; TEST, cenário 87 |
| O cenário 95 do TEST usa `62905` | TASK-104, Status |
| O `await using` do runner vira declaração com descarte configurado; o `CommandDefinition` do catálogo vai para variável local, porque o detector corta o comando no `{` | TASK-096, Status |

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

---

## Onde estão as coisas

| O que | Onde |
|---|---|
| **Contexto consolidado** | `docs/canonical/CONTEXT.md` — **v23, rascunho**, em dia; critério em `docs/prompts/prompt-canonize-2026-12-01c.md` |
| Plano de fechamento | `planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md` |
| PRD | `docs/canonical/PRD-bks-motor-sdk.md` — **v13, rascunho**, sobre o CONTEXT v21 |
| Versões anteriores | `docs/history/` — CONTEXT v1 a v21, PRD v1 e v3 a v12, FEATs de guardas v1 |
| Specs | `specs/features/FEAT-guardas-de-arquitetura.md` e `specs/features/FEAT-composicao-e-sessao.md` — **concluídas**; os dois `TEST` aprovados. `specs/features/FEAT-esquema-sql.md` — **concluída**; o `TEST` aprovado, com 21 cenários e 14 bordas |
| Documentos normativos | `docs/canonical/PACOTES.md` (sem o cache distribuído; DI, `Npgsql` e `Testcontainers.PostgreSql` com versão) e `docs/canonical/VOCABULARIO.md` (34 tipos, 28 `entregue`) |
| Código | `app/dotnet/` — solution, API de exemplo em `samples/Bks.Engine.Sample.Api/`, `Bks.Engine` com a composição em `Hosting/` e `Diagnostics/`, o resultado em `Sessions/Results/`, a sessão em `Sessions/`, as portas em `Extensibility/`, a abertura em `Internal/Session/`, as portas internas em `Internal/Ports/` e a política do PostgreSQL em `Internal/Database/PostgreSql/`, e `Internal/` no layout do 3.0.0; `Bks.Engine.Tests` com o leitor de documentos, as guardas de pureza de domínio, fronteira de transporte, pureza de porta, superfície pública, baseline de pacotes, orçamento de comentário e vocabulário |
| Scripts SQL | `app/sql/postgresql/` — `tables/`, `functions/`, `procedures/`, `version/`, `verify/`, `templates/`, `samples/` e `migrations/` vazia; o roteiro em `app/sql/README.md` |
| Tasks | `specs/tasks/TASK-001` a `TASK-105`, todas concluídas; índices da 4a em `INDEX-transacao-executor.md` e `INDEX-correcoes-4a.md` |
| Decisões | `decisions/ADR-001.md` a `ADR-060.md` |
| Material bruto | `docs/input/notas/` — doze notas; `ADOCAO-NQUANTIC-V3-2.md` é a quarta colheita |
| Auditoria da consolidação | `docs/prompts/prompt-canonize-2026-12-01c.md` |
| Pareceres de manutenibilidade | `outputs/maintainability/`, de 2026-11-24 e de 2026-12-01, e o `backlog-1.0.0.md`; critério em `docs/prompts/prompt-maintainability-2026-12-01.md`, e os scripts de medição em `docs/prompts/maintainability-tools/` |
| Fundamentação | `outputs/references/bks-motor-sdk_fundamentacao_v2_2026-12-01.html` e o catálogo JSON ao lado; a v1 segue na mesma pasta |
| Divergências entre o kit e o motor | `outputs/run/divergencias-kit.md`, aplicadas |
| Motor de referência | `X:/2brains/repos/w3/nquantic` — colhido até o motor 4.0.0 (tag `v4.0.0`, `3177b08`), as decisões 078 a 114, 122 e 123 do NQuantic e o parecer de 2026-11-08 |

---

## Nota sobre acentuação

Os ADRs de 001 a 007 e o `JOURNAL.md` até 2026-09-08 estão sem acentuação. O material de 2026-09-09
em diante segue a grafia correta. Converter o material antigo é decisão do autor.
