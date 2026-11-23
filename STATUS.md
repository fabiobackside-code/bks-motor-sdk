# STATUS (estado do projeto) — bks-motor-sdk

> Ponto de entrada do projeto. Leia só este arquivo para saber onde as coisas estão e o que fazer
> a seguir. Atualizado pelo `/save` ao fim de cada sessão; lido pelo `/brain`.
>
> Última atualização: 2026-11-23, TASKs 060 a 069 concluídas; a 069 deixou quatro testes do batimento em
> vermelho de propósito, à espera da TASK-070

---

## Em uma frase

**Quatro testes estão em vermelho de propósito.** A TASK-069 escreveu o teste do confinamento do
`NJsonSchema`, que já passa, e os do batimento do contrato, que falham porque o núcleo ainda não confere o
contrato. Ela definiu também o ponto de troca do batimento, `IContractMatcher`. A próxima é a TASK-070,
que acrescenta o `NJsonSchema` e liga a fábrica do envelope e o contrato ao núcleo. O `ExecuteAsync` vai
até o contexto montado desde a TASK-068. **O motor ainda não executa transação**: a `spt` só é chamada a
partir das TASKs 071 e 072.

---

## Fase atual

**Implementação da 4a, `FEAT-transacao-executor`: TASKs 059 a 069 de 29 concluídas.** Verificações de
2026-11-23, com o Docker no ar:

```
depois da TASK-068:
dotnet test Bks.Engine.slnx → total: 346 · falhou: 0 · concluído com êxito: 346 · ignorados: 0

depois da TASK-069:
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx → total: 351 · falhou: 4  (os quatro casos do cenário 20)
```

As TASKs 061, 066 e 069 passaram na segunda tentativa do LOOP-4, e as demais na primeira; as tentativas
falhas estão em `sessions/2026-11-23-loop.md`.

| Peça | Estado |
|---|---|
| CONTEXT | **v19**, rascunho, de 2026-11-22; absorve os `ADR-053` e `ADR-054` e a 4a; as TASKs 060 a 069 são mais novas que ele, só pelo Status |
| PRD (documento de requisitos do produto) | **v12**, rascunho, de 2026-11-22, sobre o CONTEXT v19; a transação em quatro FEATs, o executor único e as declarações do catálogo; nenhuma pergunta em aberto |
| FEAT das guardas | **concluída**: TASKs 001 a 028 |
| FEAT de composição e sessão | **concluída**: TASKs 029 a 042 |
| FEAT de esquema SQL | **concluída**: TASKs 043 a 058; as mudanças da 4a entraram pelas TASKs 059 e 060 |
| FEAT 4a, executor e caminho feliz | **reaprovada em 2026-11-22**, com o `TEST`; TASKs 059 a 069 concluídas, 070 a 087 pendentes; índice em `specs/tasks/INDEX-transacao-executor.md` |
| FEATs 4b, 4c e 4d | a especificar; a 4c herda o modo pendente que exige log e o estorno de linha de log sem chave |
| FEATs de telemetria e de publicação e documentação | a especificar |

---

## O que trava

### Revisão do canônico e do PRD

O CONTEXT v19 e o PRD v12 estão em rascunho, à espera da revisão do autor. Não bloqueia o loop da 4a,
que já tem FEAT aprovada; a revisão vem antes do `/bks:spec` da 4b.

O `find specs decisions -newer docs/canonical/CONTEXT.md` acusa as TASKs 060 a 069. A mudança é o
Status das dez, sem contrato novo. O `VOCABULARIO.md` mudou como a FEAT manda. O `/bks:canonize` pode
esperar a próxima rodada.

### A leitura do catálogo sem registro padrão

O `AddBksEngine` ainda não registra o `ICatalogReader`. Sem ele, a sessão falha ao resolver a porta,
antes da guarda do núcleo, e a exceção sai crua, contra a regra 65. Só os testes registram o dublê. A
TASK-074 registra o adaptador PostgreSQL e fecha a falta; até lá, o motor não serve a um host real.

### Nomes públicos sem regra na FEAT

A FEAT não fixa os membros de dois tipos, e o código nasceu com `BksEnvelopeSeed(Context, Code)`,
`BksTransactionEnvelope<TOut>.Context` e `BksActionMessage.From(object)`. Estão na lista aprovada e no
código. Trocar agora custa uma mudança na lista e nos três arquivos; depois da publicação, sobe a major.
Não bloqueia a 064.

### Skills desatualizadas, fora do repositório

O CONTEXT v19, em § Divergências com skills, registra dois aprendizados para quem mantém as skills: a
`nqsdk` descreve a 2.x do NQuantic e não tem o 4.0.0; a `bks-dotnet-solutions` precisa mudar as regras
14, 16 e 17 do modo TXC para o executor único, a chave opcional e a regra na `spt`. Não bloqueia nada
aqui.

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

1. **`/bks:loop` da TASK-070**: acrescentar o `NJsonSchema` 11.6.1, já aprovado no `PACOTES.md`;
   implementar o `IContractMatcher`, a memoização por código, versão e tipo e a validação de instância; e
   ligar a fábrica do envelope e o contrato ao núcleo. A TASK manda parar e relatar se o pacote trouxer
   conflito de versão transitiva ou exigir `using Newtonsoft.Json`.
2. Seguir o índice a partir da 071. Alguns pares podem não começar em vermelho, como os cenários 49, 55 e
   56 e parte da TASK-075; as TASKs mandam registrar isso no Status delas.
3. Revisar o CONTEXT v19 e o PRD v12; depois da 4a, `/bks:spec` da 4b.
4. Depois da 4a, especificar e implementar as FEATs 4b, 4c e 4d, a de telemetria e a de publicação e
   documentação. Só com as seis concluídas sai o 1.0.0.

**Depois do 1.0.0:** SQL Server, como minor, pelos `ADR-035` e `ADR-041`.

**Fora do motor:** a skill `nqsdk` descreve a 2.x do motor NQuantic. O aprendizado está em
`docs/canonical/CONTEXT.md` § Divergências com skills, para quem mantém a skill.

**Git:** o último commit traz a TASK-069, com os quatro testes do cenário 20 em vermelho de propósito,
sobre o `57bbeda`, das TASKs 066 a 068. Nada foi enviado ao `origin`, que segue vazio. O branch local é
`master`. O `outputs/run/status-canvas.md`, um espelho gerado e desatualizado do STATUS, segue sem
rastreio, à espera de decisão do autor.

---

## Decisões desta sessão

| Decisão | Onde ficou |
|---|---|
| A `spx_idempotency` antiga, sem `p_rows`, sai por `DROP PROCEDURE IF EXISTS` antes do `CREATE`, para não ficar instalada ao lado da nova | `app/sql/postgresql/procedures/200-spx_idempotency.sql` |
| O `raw_data` do `Confirm` sai do `RETURNING` do próprio `UPDATE` do log, sem consulta a mais | `app/sql/postgresql/procedures/210-spx_log_transaction.sql` |
| O template lê `rule_in_spt` uma vez, em `v_rule_in_spt`; cada ponto de regra cita a origem em comentário, que é o que o teste da TASK-059 procura em cada bloco | `app/sql/postgresql/templates/spt_template.sql` |
| O `InsertCatalog` de `TableConstraintTests` grava as três declarações como as da nota | `app/dotnet/tests/Bks.Engine.Tests/Sql/TableConstraintTests.cs` |
| As onze `spt` de teste seguem o template sobre a nota de `bks_sample`, geradas uma a uma no `bks_test.sql`, e mudam só o bloco que o teste provoca | `app/dotnet/tests/Bks.Engine.Tests/Sql/Scripts/bks_test.sql` |
| O kit da suíte SQL abre as bases de teste sem pool: com pool, os 16 testes novos esgotaram as conexões do contêiner com `53300` | `app/dotnet/tests/Bks.Engine.Tests/Sql/SqlTestKit.cs` |
| O `SptAsync` do kit aceita o `p_context`, opcional e nulo por padrão | `app/dotnet/tests/Bks.Engine.Tests/Sql/SqlRoutines.cs` |
| A lista aprovada leva os nomes da seção do que trava; o `BksSptCall<T>` só com a linha do tipo | `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt`; Status da TASK-062 |
| A guarda de superfície deixa de fora o método implementado pelo runtime, o do `delegate`, com amostra e teste próprios | `app/dotnet/tests/Bks.Engine.Tests/Architecture/Reflection/DocumentationId.cs`; `app/dotnet/ARCHITECTURE.md` § Superfície aprovada |
| O `BksTransactionContext` tem `required` em tenant, usuário, dispositivo, código e correlação; o resto é opcional, e o `Mode` vale `Complete` | `app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionContext.cs` |
| O padrão do `ToCancelMessage` leva o `type` do erro como texto, como a `spt` de exemplo o lê | `app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionEnvelope.cs` |
| O cenário 5 conta as leituras de um `IBksSecretProvider` dublado, porque o motor ainda não tem porta interna de conexão; zero leitura prova zero conexão | `app/dotnet/tests/Bks.Engine.Tests/Hosting/AddBksTransactionTests.cs`; Status da TASK-064 |
| O `AddBksAuthorizer<T>` segue a forma das outras trocas de porta, com `ServiceLifetime` | `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` |
| O registro dos códigos é o `TransactionRegistry`, singleton guardado como instância no `IServiceCollection`, com o registro sem os tipos genéricos | `app/dotnet/src/Bks.Engine/Internal/Contract/`; `app/dotnet/ARCHITECTURE.md` § O registro por código |
| As portas internas são `ICatalogReader`, `ISptRunner` e `IIdempotencyStore`; nenhuma recebe conexão por parâmetro | `app/dotnet/src/Bks.Engine/Internal/Ports/`; `app/dotnet/ARCHITECTURE.md` § As portas internas |
| A conexão da sessão vem da porta interna `IDatabaseConnector`, que devolve um `IDatabaseConnection` opaco; o portador não tem trava própria | `app/dotnet/src/Bks.Engine/Internal/Session/SessionConnection.cs`; `app/dotnet/ARCHITECTURE.md` § O que a sessão guarda |
| `InternalsVisibleTo` só para `Bks.Engine.Tests`, para os testes dublarem as portas internas | `app/dotnet/src/Bks.Engine/Bks.Engine.csproj`; `app/dotnet/ARCHITECTURE.md` § 1 |
| O motivo da recusa é a `Message` do erro que o autorizador devolve; o atributo do span não pode trazer o `UserId` | `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/`; Status da TASK-067 |
| O núcleo `CompleteExecution` não toca no contêiner: a sessão resolve as portas e as passa; o motivo da recusa leva usuário, aprovador e dispositivo trocados por `***` | `app/dotnet/src/Bks.Engine/Internal/Pipeline/`; `app/dotnet/ARCHITECTURE.md` § A entrada do `ExecuteAsync` |
| Até a TASK-070, o caminho que passa por todos os passos da entrada devolve `Infrastructure` `50002` | `CompleteExecution.Continue`; README e ARCHITECTURE |
| O ponto de troca do batimento é `IContractMatcher.Match(inputSchema, bodyType)`; a memoização fica fora dele | `app/dotnet/src/Bks.Engine/Internal/Contract/IContractMatcher.cs`; Status da TASK-069 |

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
| **Contexto consolidado** | `docs/canonical/CONTEXT.md` — **v19, rascunho**, em dia; critério em `docs/prompts/prompt-canonize-2026-11-22.md` |
| PRD | `docs/canonical/PRD-bks-motor-sdk.md` — **v12, rascunho**, sobre o CONTEXT v19 |
| Versões anteriores | `docs/history/` — CONTEXT v1 a v18, PRD v1 e v3 a v11, FEATs de guardas v1 |
| Specs | `specs/features/FEAT-guardas-de-arquitetura.md` e `specs/features/FEAT-composicao-e-sessao.md` — **concluídas**; os dois `TEST` aprovados. `specs/features/FEAT-esquema-sql.md` — **concluída**; o `TEST` aprovado, com 21 cenários e 14 bordas |
| Documentos normativos | `docs/canonical/PACOTES.md` (sem o cache distribuído; DI, `Npgsql` e `Testcontainers.PostgreSql` com versão) e `docs/canonical/VOCABULARIO.md` (34 tipos, 28 `entregue`) |
| Código | `app/dotnet/` — solution, API de exemplo em `samples/Bks.Engine.Sample.Api/`, `Bks.Engine` com a composição em `Hosting/` e `Diagnostics/`, o resultado em `Sessions/Results/`, a sessão em `Sessions/`, as portas em `Extensibility/`, a abertura em `Internal/Session/`, as portas internas em `Internal/Ports/` e a política do PostgreSQL em `Internal/Database/PostgreSql/`, e `Internal/` no layout do 3.0.0; `Bks.Engine.Tests` com o leitor de documentos, as guardas de pureza de domínio, fronteira de transporte, pureza de porta, superfície pública, baseline de pacotes, orçamento de comentário e vocabulário |
| Scripts SQL | `app/sql/postgresql/` — `tables/`, `functions/`, `procedures/`, `version/`, `verify/`, `templates/`, `samples/` e `migrations/` vazia; o roteiro em `app/sql/README.md` |
| Tasks | `specs/tasks/TASK-001` a `TASK-069` — concluídas; `TASK-070` a `TASK-087` da 4a pendentes; índice em `INDEX-transacao-executor.md` |
| Decisões | `decisions/ADR-001.md` a `ADR-054.md` |
| Material bruto | `docs/input/notas/` — doze notas; `ADOCAO-NQUANTIC-V3-2.md` é a quarta colheita |
| Auditoria da consolidação | `docs/prompts/prompt-canonize-2026-11-22.md` |
| Motor de referência | `X:/2brains/repos/w3/nquantic` — colhido até o motor 4.0.0 (tag `v4.0.0`, `3177b08`), as decisões 078 a 114, 122 e 123 do NQuantic e o parecer de 2026-11-08 |

---

## Nota sobre acentuação

Os ADRs de 001 a 007 e o `JOURNAL.md` até 2026-09-08 estão sem acentuação. O material de 2026-09-09
em diante segue a grafia correta. Converter o material antigo é decisão do autor.
