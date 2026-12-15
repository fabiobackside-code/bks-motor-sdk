---
projeto: bks-motor-sdk
version: 30
status: rascunho
atualizado: 2026-12-15
fontes:
  - docs/input/notas/ADOCAO-NQUANTIC.md
  - docs/input/notas/ADOCAO-NQUANTIC-V3.md
  - docs/input/notas/ADOCAO-NQUANTIC-V3-2.md
  - docs/input/notas/ARQUITETURA.md
  - docs/input/notas/LEIA-ME.md
  - docs/input/notas/ENTREGAVEL-SCRIPTS-SQL.md
  - docs/input/notas/REGISTRO-IMPLICITO-NA-ACTION.md
  - docs/input/notas/PAPEL-DA-SPT-E-ERROS.md
  - docs/input/notas/COLECAO-DE-ERROS.md
  - docs/input/notas/STEPS-E-ACTIONS.md
  - docs/input/notas/VOCABULARIO-E-GUARDAS.md
  - docs/input/notas/MOTOR-EM-DUAS-PLATAFORMAS.md   # revogada pelo ADR-034; citada só no histórico
  - docs/input/research/SPA2.md
  - docs/input/research/spa_lancccor.sql
  - docs/input/research/spa_bloqueiosaldo.sql
  - decisions/ADR-001.md
  - decisions/ADR-002.md
  - decisions/ADR-003.md
  - decisions/ADR-004.md
  - decisions/ADR-005.md
  - decisions/ADR-006.md
  - decisions/ADR-007.md
  - decisions/ADR-008.md
  - decisions/ADR-009.md
  - decisions/ADR-010.md
  - decisions/ADR-011.md
  - decisions/ADR-012.md
  - decisions/ADR-013.md
  - decisions/ADR-014.md
  - decisions/ADR-015.md
  - decisions/ADR-016.md
  - decisions/ADR-017.md
  - decisions/ADR-018.md
  - decisions/ADR-019.md
  - decisions/ADR-020.md
  - decisions/ADR-021.md
  - decisions/ADR-022.md
  - decisions/ADR-023.md
  - decisions/ADR-024.md
  - decisions/ADR-025.md
  - decisions/ADR-026.md
  - decisions/ADR-027.md
  - decisions/ADR-028.md
  - decisions/ADR-029.md
  - decisions/ADR-030.md
  - decisions/ADR-031.md
  - decisions/ADR-032.md
  - decisions/ADR-033.md
  - decisions/ADR-034.md
  - decisions/ADR-035.md
  - decisions/ADR-036.md
  - decisions/ADR-037.md
  - decisions/ADR-038.md
  - decisions/ADR-039.md
  - decisions/ADR-040.md
  - decisions/ADR-041.md
  - decisions/ADR-042.md
  - decisions/ADR-043.md
  - decisions/ADR-044.md
  - decisions/ADR-045.md
  - decisions/ADR-046.md
  - decisions/ADR-047.md
  - decisions/ADR-048.md
  - decisions/ADR-049.md
  - decisions/ADR-050.md
  - decisions/ADR-051.md
  - decisions/ADR-052.md
  - decisions/ADR-053.md
  - decisions/ADR-054.md
  - decisions/ADR-055.md
  - decisions/ADR-056.md
  - decisions/ADR-057.md
  - decisions/ADR-058.md
  - decisions/ADR-059.md
  - decisions/ADR-060.md
  - decisions/ADR-061.md
  - decisions/ADR-062.md
  - decisions/ADR-063.md
  - decisions/ADR-064.md
  - specs/features/FEAT-guardas-de-arquitetura.md
  - specs/features/FEAT-composicao-e-sessao.md
  - specs/tests/TEST-guardas-de-arquitetura.md
  - specs/tests/TEST-composicao-e-sessao.md
  - specs/features/FEAT-esquema-sql.md
  - specs/tests/TEST-esquema-sql.md
  - specs/features/FEAT-transacao-executor.md
  - specs/tests/TEST-transacao-executor.md
  - specs/features/FEAT-idempotencia-replay-cache.md
  - specs/tests/TEST-idempotencia-replay-cache.md
  - specs/features/FEAT-pendente-decisao.md
  - specs/tests/TEST-pendente-decisao.md
  - specs/features/FEAT-recuperacao-estorno.md
  - specs/tests/TEST-recuperacao-estorno.md
  - specs/features/FEAT-validacao-posprocessamento-avaliacao.md
  - specs/tests/TEST-validacao-posprocessamento-avaliacao.md
  - specs/features/FEAT-telemetria.md
  - specs/tests/TEST-telemetria.md
  - specs/tasks/TASK-001 a TASK-171
  - specs/tasks/INDEX-esquema-sql.md
  - specs/tasks/INDEX-transacao-executor.md
  - specs/tasks/INDEX-correcoes-4a.md
  - specs/tasks/INDEX-idempotencia-replay-cache.md
  - specs/tasks/INDEX-pendente-decisao.md
  - specs/tasks/INDEX-recuperacao-estorno.md
  - specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md
  - specs/tasks/INDEX-telemetria.md
  - STATUS.md                                       # desvios da 4c-2 e a decisão reconfirmada de 2026-12-07
  - commit 5515fb5                                  # o encerramento condicional, p_close_unlogged
  - commit f01428e                                  # o cancelamento que não é da chamada, na [50] crítica, desfaz
  - commit 3406b0b                                  # a telemetria entregue
  - app/dotnet/ARCHITECTURE.md § 9                  # a lista de nomes da telemetria e o valor unregistered
  - app/dotnet/ARCHITECTURE.md                      # só a seção da recuperação, conferida na TASK-142
  - docs/canonical/VOCABULARIO.md                   # conferido contra a regra 43 da 4d
  - outputs/maintainability/backlog-1.0.0.md
  - decisions/ADR-065.md                            # a publicação vai para o GitHub
  - outputs/run/revisao-1.0.0.md                    # o resultado da T-17, aprovado pelo autor em 2026-12-14
  - planos/PLAN-fechamento-1-0-0-e-serie-txc-2026-12-01.md   # o resultado das T-18 a T-22
  - outputs/maintainability/*_2026-12-14.html       # a avaliação final do 1.0.0
  - specs/features/FEAT-transacao-executor.md      # regra 65, emendada em 2026-12-15
  - commit 143f788                                  # o cancelamento na abertura da sessão
  - STATUS.md                                       # o caminho mínimo, decidido pelo autor em 2026-12-15
---

# CONTEXT — bks-motor-sdk

Contexto canônico consolidado. Fonte para o `/prd` e, depois, o `/spec`.

Este documento não introduz decisão: consolida o que já está fechado nas notas de
`docs/input/notas/`, nos ADRs 001 a 065, nas três FEATs concluídas — `FEAT-guardas-de-arquitetura`,
`FEAT-composicao-e-sessao` e `FEAT-esquema-sql` — e na `FEAT-transacao-executor`, a 4a, concluída em
2026-11-24 e, com a emenda aprovada em 2026-12-01, em 2026-12-02. Consolida também a
`FEAT-idempotencia-replay-cache`, a 4b, concluída em 2026-12-03, a `FEAT-pendente-decisao`, a 4c-1,
concluída em 2026-12-03, e a `FEAT-recuperacao-estorno`, a 4c-2, concluída em 2026-12-07. A
`FEAT-validacao-posprocessamento-avaliacao`, a 4d, fechou em 2026-12-11, e a `FEAT-telemetria`, em
2026-12-14. O 1.0.0 foi publicado em 2026-12-15. Onde a fonte
é omissa, o ponto aparece em **Perguntas em aberto**, nunca preenchido por inferência.

As mudanças de cada versão anterior estão no arquivo dela em `docs/history/`: a da v28 para a v29 — a
telemetria entregue —, em `docs/history/CONTEXT-v29-2026-12-15.md`; a da v27 para a v28 — a
4d entregue —, em `docs/history/CONTEXT-v28-2026-12-14.md`; a da v26 para a v27 — o
fechamento da 4c-1 e a 4c-2 entregue —, em `docs/history/CONTEXT-v27-2026-12-13.md`; a da v25 para a v26 — a
4c-1 especificada —, em `docs/history/CONTEXT-v26-2026-12-03.md`; a da v24 para a v25 — a 4b
entregue —, em `docs/history/CONTEXT-v25-2026-12-03.md`; a da v23 para a v24 — a
emenda da 4a entregue —, em `docs/history/CONTEXT-v24-2026-12-02.md`; a da v19 para a v20 — a 4a
concluída e o ADR-055 —, em `docs/history/CONTEXT-v20-2026-12-01.md`; a da v21 para a v22 — os ADR-059 e
060 —, em `docs/history/CONTEXT-v22-2026-12-01.md`; a da v20 para a v21 — os ADR-056 a
058 —, em `docs/history/CONTEXT-v21-2026-12-01.md`; a da v18 para a v19 — a
especificação da transação e os ADR-053 e 054 —, em `docs/history/CONTEXT-v19-2026-11-24.md`; a da v17 para a v18 —
o esquema SQL concluído e o ADR-052 —, em `docs/history/CONTEXT-v18-2026-11-22.md`; a da v16 para a v17 — o
esquema SQL e os ADR-049 a 051 —, em `docs/history/CONTEXT-v17-2026-11-17.md`; a da v15 para a v16, em
`CONTEXT-v16-2026-11-16.md`; as anteriores, de `CONTEXT-v3` a `CONTEXT-v15`.

## O que mudou desde v29

A v30 registra o fechamento e a publicação do 1.0.0. Entram a revisão independente e as correções que o autor
aprovou (T-16 e T-17), a publicação e o pacote documental (T-18 e T-19), a arquitetura (T-20), a avaliação
final (T-21) e a tag (T-22). Entra também o ADR-065, que leva a publicação ao GitHub. Build sem aviso e suíte
`total: 1095 · falhou: 0 · ignorados: 0` no commit da tag, `9144a17` [STATUS.md; plano de fechamento, T-22].

| O que mudou | v29 | v30 | Fonte |
|---|---|---|---|
| reenvio da decisão de cancelar sem saída | `60999` | o cancelamento pedido pelo consumidor é sucesso com valor nulo, como na primeira vez; a linha cancelada por outro motivo, como a compensação, segue com `60999` | FEAT-pendente-decisao regra 16, emenda do autor de 2026-12-14; revisão do 1.0.0, R-10 |
| cancelamento que sobe como exceção | toda `OperationCanceledException`, exceto na `[50]` | só a do token da chamada, em todo o motor. A que nasce dentro de uma porta, como o tempo limite de um cliente HTTP, é exceção como as outras: `50002` no pipeline, `50001` na abertura da sessão | revisão do 1.0.0, R-02 e R-08; commit `143f788` |
| exceção antes do commit do `Execute` | sem regra própria | vira `50002` e conclui a chave em 3; a exceção do runner no `Execute` deixa a chave em 1 | revisão do 1.0.0, R-01 |
| desfazer que falha na decisão | não ia à trilha | vai à trilha, e a recuperação lê `CompensationFailed` | revisão do 1.0.0, R-05 |
| saída de tipo valor no `Confirm` vazio | herdava errado | herda a do `Execute`, pelo indicador de resposta sem payload | revisão do 1.0.0, R-06 |
| papel do banco | um papel só, dono e aplicação | `bks.spx_grant_runtime(p_role)`: rotinas `SECURITY DEFINER` com `search_path = pg_catalog, bks, pg_temp`, e o papel de runtime só com leitura e execução | revisão do 1.0.0, R-07; T-18 |
| canal na métrica da abertura | o do cabeçalho | o da identidade resolvida, vazio antes dela | revisão do 1.0.0, R-03 |
| texto do cabeçalho | com a credencial | a credencial sai `***` | revisão do 1.0.0, R-04 |
| versão | sem versão fixada | `1.0.0` no `.csproj`, igual à do assembly, à do script de versão e à do `verify.sql`, conferida por teste | plano de fechamento, T-18 |
| destino da publicação | GitLab Package Registry e release do GitLab, pela pipeline | release do GitHub com o pacote, os símbolos e os scripts, e o pacote no GitHub Packages; a pipeline do GitLab fica sem uso | ADR-065 |
| artefato de arquitetura | pendente | `outputs/ARCH-bks-motor-sdk.md`, com os diagramas em `outputs/arquitetura/` | plano de fechamento, T-20 |
| meta de manutenibilidade | 85 ou mais | não atingida: motor 82,0, API de exemplo 74,5, SQL 77,0; o autor aceitou fechar pelo caminho mínimo, com o resto para uma 1.0.x | avaliação de 2026-12-14; STATUS.md, decisão de 2026-12-15 |

A regra 65 da `FEAT-transacao-executor` mandava propagar toda `OperationCanceledException`. O autor a emendou
em 2026-12-15 para o comportamento da correção da revisão: só o cancelamento do token da chamada propaga.
[FEAT-transacao-executor regra 65]

Nada contradiz o material de `docs/input/`.

**Contagem:** nenhuma pergunta em aberto. Divergências com skills: 6, as mesmas da v29.

---|---|---|---|
| composição | descrita, sem código | entregue: `AddBksEngineTelemetry(Action<BksTelemetryOptions>)`, com `ServiceName` obrigatório, `Tracing` e `Metrics`; recusa na subida sem o `AddBksEngine`, na segunda chamada e com o nome vazio | FEAT-telemetria regras 1 a 7; TASK-161, Resultado |
| span das operações | só o `bks.transaction.execute`, aberto por toda operação | um por operação pública, `bks.transaction.{operação}`, com `bks.transaction.code`, `bks.channel` e o número sequencial único (NSU) em `bks.transaction.id` quando a operação acha ou gera a transação | FEAT regras 8 e 9; TASK-163, Resultado |
| span da `spt` | `bks.spt.exec`, com `bks.procedure` | `CALL {spt}`, de cliente, na convenção de banco do OpenTelemetry: `db.system.name`, `db.operation.name`, `db.stored_procedure.name` e a action em `bks.transaction.action`. O `bks.procedure` saiu | FEAT regra 10; TASK-165, Resultado |
| spans de leitura e gravação do log | `bks.pending.recover` e `bks.execution.record` | `bks.transaction.read` na leitura pela recuperação; o de gravação saiu, porque a `spt` grava o log | FEAT regras 11 e 12 |
| spans das etapas | `step.10` e `step.50` constantes internas | as quatro etapas são constantes públicas de `BksDiagnostics`; o `step.50` leva `bks.postprocessing.critical` | FEAT regras 14 e 15 |
| estorno automático no trace | — | o evento `bks.reversal.automatic` no span da operação, com o desfecho do desfazer | FEAT regra 16 |
| métricas | cinco, só a da sessão implementada | seis: o `bks.spt.duration` virou `db.client.operation.duration`, e entrou o `bks.postprocessing.reversals` | FEAT regras 17 a 21; TASK-167, Resultado |
| atributo de modo da duração | o modo da execução | `bks.operation`, com as oito operações | FEAT regra 18 |
| desfecho da chave | o número do estado | texto de conjunto fechado: `registered`, `replayed`, `in_progress`, `key_conflict` | FEAT regra 20; TASK-165, Resultado |
| código na métrica | — | o código registrado ou `unregistered` | ARCHITECTURE § 9, depois da TASK-171 |
| lista de nomes | artefato pendente da FEAT de telemetria | a seção 9 do `ARCHITECTURE.md`, conferida nos dois sentidos por uma guarda nova; as guardas passam a treze | FEAT regras 25 e 26; TASK-168 e TASK-169, Resultado |
| chave no trace | crua, sem aviso | crua; o README do motor diz que o acesso ao backend de traces é controle de segurança | FEAT regra 24; TASK-170, Resultado |
| o valor `postgresql` | — | interno ao motor, porque a guarda que recusa nome de banco na superfície pública o barrou como constante | TASK-165, Resultado |

Nada contradiz o material de `docs/input/`.

**Contagem:** nenhuma pergunta em aberto. Divergências com skills: 6, a exceção do `IOptions<T>` e cinco
aprendizados da `bks-dotnet-solutions`, o do reenvio, o da 4c-1, o da 4c-2, o da 4d e o da telemetria.

---

## Propósito do produto

`bks-motor-sdk` é um **componente reusável** que padroniza o fluxo transacional de APIs e serviços
sobre banco relacional. Não é serviço: não tem host, interface nem ponto de entrada de produção — é
referenciado por quem executa a transação. [CLAUDE.md, ARQUITETURA.md]

O motor existe para dar, de forma reusável e verificável, o que hoje se reescreve a cada projeto:

- **fluxo padronizado** em etapas de ordem fixa, com pontos de extensão declarados
- **contrato único de acesso a dados** — toda transação fala com o banco pela mesma assinatura
- **ciclo de vida explícito da transação**, com estado durável, recuperação e compensação
- **idempotência orquestrada**, com replay barato
- **observabilidade embutida**, sem a aplicação montar span à mão

O ponto de partida foi o motor do NQuantic (`nq-sdk`), tomado como **referência consultável e não
normativa**. A consolidação de 2026-09-08 divergiu dele em quase todos os eixos, por decisão
deliberada: sai o vocabulário bancário, sai o cofre de credencial, sai a hierarquia de agência, sai
o acoplamento a um schema legado. [ARQUITETURA.md, ADR-001 a ADR-004]

> Estado do `nq-sdk` em 2026-09-07: só `Core/Domain` e `Core/Enums` implementados. O que se herdou
> foi desenho, não implementação. [`[INFERIDO]` em ARQUITETURA.md]

`[AUTOR]` Em 2026-09-29 o autor fez uma **segunda colheita** do NQuantic, já validado e com o motor
e a segurança maduros. O NQuantic é específico de transacionamento financeiro e bancário, apoiado em
conceitos do BANPARÁ. O `bks-motor-sdk` é **amplo e genérico**: são as ideias do autor para
transformar qualquer solução de software num sistema apoiado em transações.

O critério da colheita:
- a **essência** do NQuantic entra: estruturação de código, pipeline de execução, integração com
  banco, sistema apoiado em stored procedures transacionais e auxiliares;
- o que é **bancário** sai;
- a segurança fica **concentrada no motor**, não num segundo componente.

[ADR-014]

### O que o motor dá, e o que ele não decide

`[AUTOR]` **O motor conduz a transação; a aplicação decide o negócio; a `spt` faz o ACID.** O
executor que o consumidor escreve deriva de uma base do motor, e a base encadeia `Validate → regra →
Execute → Confirm`, com o `Cancel` de compensação no desvio. O consumidor escreve a regra
(`ApplyRuleAsync`) e, quando precisa, a chamada a sistema externo antes ou depois da `spt` em cada
ação. Quem decide o que fazer com uma transação recuperada continua sendo o consumidor. [ADR-039]

> Até a v12 valia o contrário: "o motor não orquestra a cadeia de actions; quem encadeia é o
> cliente" (ADR-011). O autor trocou a autonomia do encadeamento pela dedutibilidade que o NQuantic
> 3.0.0 mostrou: uma forma só de escrever transação, e o `try`/`catch` de compensação fora do código do
> consumidor. [ADR-039, ADOCAO-NQUANTIC-V3.md]

`[AUTOR]` A régua da construção é a do NQuantic 3.0.0: **um desenvolvedor pleno deduz onde cada coisa
está e o que acontece em cada etapa.** [ADR-039, ADR-041]

---

## A plataforma

`[AUTOR]` O componente é **só .NET 10**. A decisão de 2026-09-10 de construí-lo também em Go foi
revogada em 2026-10-12: não há implementação Go, nem agora nem como fatia posterior. [ADR-034]

| | |
|---|---|
| Plataforma | .NET 10, `net10.0`, sem multi-targeting; solution `.slnx` |
| Entregável | **um projeto, um assembly, um pacote NuGet: `Bks.Engine`**, mais os scripts SQL [ADR-033] |
| Adaptador de banco | dentro do mesmo assembly, em `Internal/`, fora da superfície pública [ADR-035] |
| Isolamento do driver | por **guarda de arquitetura**, não por pacote separado [ADR-033] |
| Especificação | um documento por artefato; sem material comum e derivados por plataforma [ADR-034] |
| Repositório | um só; código em `app/dotnet/`, scripts em `app/sql/` |

**O componente único tem um custo declarado.** `Npgsql` e `Dapper` entram no grafo de todo consumidor,
e quando o SQL Server entrar, `Microsoft.Data.SqlClient` também. Se isso pesar, a saída é voltar a
separar pacote, o que muda a superfície de instalação e sobe a major. [ADR-033]

**Como fica a direção núcleo → adaptador.** Antes, a referência de projeto garantia que o núcleo não
dependesse do driver. Com um assembly só, quem garante é a guarda: cada pasta tem um papel, e o papel
diz o que ela pode referenciar (§ Vocabulário normativo e guardas). [ADR-033, ADR-035]

### Quando um detalhe de linguagem parece bater numa regra

`[AUTOR]` **Toda revisão valida se um detalhe de implementação da linguagem quebra uma regra já
definida — e, antes de mudar a regra, verifica se o que quebrou foi a regra ou a leitura dela.** Se só
a forma está em risco, a forma cede. Se o comportamento está em risco, a regra vence e o código muda,
ainda que fique menos idiomático. Mudança de regra exige decisão do autor e, se contradiz ADR fechado,
atualização do ADR. [ADR-013]

O caso que originou isto: a regra "o núcleo não depende de framework, driver ou transporte" pareceu
quebrada pelo OpenTelemetry. **A regra estava certa** — o OpenTelemetry se divide em API e SDK, e a
fronteira real é essa. O erro foi julgar o detalhe pela embalagem (nome e origem do pacote) em vez do
papel que ele cumpre. [ADR-013, ADR-022]

### O transporte do resultado

O motor devolve `BksResult<T>`, carregando a coleção de erros em `IReadOnlyList<BksError>`. O chamador
testa `result.IsSuccess`. Erro de negócio não vira exceção, e a coleção chega inteira ao chamador.
[ADR-008, mantido pelo ADR-034]

### Layout do repositório

```
bks-motor-sdk/
  docs/canonical/     o canônico — a lei
  specs/              FEAT/TEST/TASK
  app/
    dotnet/           o componente e a API de exemplo
    sql/              scripts de banco
```

**O componente** [FEAT-guardas-de-arquitetura, ADR-033, ADR-035]:

```
app/dotnet/
  Bks.Engine.slnx
  Directory.Build.props
  src/
    Bks.Engine/       Hosting/ Diagnostics/ Sessions/ Sessions/Results/
                      Sessions/Transactions/ Extensibility/
                      Internal/Session/  Internal/Pipeline/  Internal/Contract/
                      Internal/Ports/    Internal/Domain/
                      Internal/Database/PostgreSql/
  tests/
    Bks.Engine.Tests/
      Architecture/   PublicApi/   Contracts/   e o espelho de src/
  samples/
    Bks.Engine.Sample.Api/   teste manual; fora do pacote; três domínios e sql/ próprio [ADR-037, ADR-046]
  README.md · ARCHITECTURE.md · DEBUG.md · CHANGELOG.md
```

**`Internal/` responde uma pergunta por pasta** [ADR-039]: como a sessão abre (`Session`), o que roda
em cada etapa (`Pipeline`), o que o catálogo confere (`Contract`), todo SQL e todo driver
(`Database/{Banco}`), o que a suíte dubla (`Ports`), o que é puro (`Domain`). A árvore de
`tests/` espelha a de `src/`, e `PublicApi/` guarda a lista aprovada da superfície. `Contracts/` traz
a suíte de conformidade do cache, publicada como código-fonte [ADR-040, ADR-041].

**Scripts SQL: `app/sql/{dialeto}/{tipo}/`, com prefixo numérico que dá a ordem de execução**, como
no NQuantic. [ADR-015, ADR-049, FEAT-esquema-sql]

```
app/sql/
  postgresql/
    tables/       000-schema.sql · 010-schema_version.sql · 020-transaction_catalog.sql
                  030-business_log.sql · 040-idempotency.sql · 050-idempotency_attempt.sql
    functions/    100-fcn_idempotency.sql · 110-fcn_idempotency_attempt.sql
    procedures/   200-spx_idempotency.sql · 210-spx_log_transaction.sql
                  220-spx_recover_transaction.sql · 230-spx_reverse_transaction.sql
                  240-spx_grant_runtime.sql
    version/      990-schema_version_1_0_0.sql
    templates/    spt_template.sql      normativo, não executa
    samples/      900-sample_schema.sql · 910-spt_sample_note.sql
                  920-spt_sample_note_reversal.sql · 930-spt_sample_note_read.sql
    verify/       verify.sql
    migrations/   vazia no 1.0.0
  sqlserver/      não existe até a fase do SQL Server
```

A instalação nova roda `tables/`, `functions/`, `procedures/` e `version/`, nessa ordem, e o último
script grava `1.0.0` em `bks.schema_version`; rodar duas vezes não falha. Os objetos do motor vivem
no schema `bks`; as `spt` do consumidor ficam no schema dele. [ADR-049]

### O banco

`[AUTOR]` O motor é preparado para integrar com qualquer banco SQL, **preferencialmente
PostgreSQL**. O foco é **PostgreSQL ou Supabase**. O dialeto primário e padrão é o **PostgreSQL**.
[ADR-015, ADR-035]

| | Decisão |
|---|---|
| `spt` | `PROCEDURE` chamada por `CALL`, em **conexão direta** (`Npgsql`) |
| Supabase | alvo de hospedagem do PostgreSQL; o RPC via PostgREST **não** é caminho do motor, porque só expõe `FUNCTION` |
| saída | parâmetros `INOUT` |
| payload e envelope | `jsonb`, **sem teto** — o `VARCHAR(8000)` do NQuantic era limite de SQL Server |
| SQL Server | fase própria depois da F1, pela chave de banco; o que foi escrito para ele na v3 fica como forma a portar [ADR-035] |

`[INFERIDO]` Por que `PROCEDURE`: no PostgreSQL só a `PROCEDURE` chamada por `CALL`, fora de bloco
transacional aberto, pode fazer `COMMIT` e `ROLLBACK`. A `FUNCTION` roda inteira na transação de
quem chama. Como a `spt` controla o próprio escopo (ADR-005), ela precisa ser `PROCEDURE`.
[ADR-015]

### A escolha do banco

`[AUTOR]` O banco é escolhido por configuração, e a escolha não aparece no resto da superfície.
[ADR-035]

| | Decisão |
|---|---|
| Onde se escolhe | chave nas options do `AddBksEngine`: enum público `BksDatabase`, em `Bks.Engine.Hosting` |
| Padrão | `PostgreSql`, valor zero do enum |
| Alcance | **um banco por motor**; log, chave, trilha e catálogo ficam num banco só [ADR-049] |
| Quem responde pela escolha | **a composição**: `Hosting` lê a chave e registra a implementação interna daquele banco — o runner da `spt`, a leitura do catálogo e do log, o armazenamento da chave de idempotência e a política da string de conexão |
| Onde vivem os adaptadores | `Internal/Database/{Banco}/`, `internal`, um por banco |
| O que não muda com o banco | sessão, transação, envelope e resultado: o código do consumidor é o mesmo |
| Runner | **interno**; não há runner do consumidor. Meio que não seja `spt` é versão menor do motor [ADR-039] |
| F1 | **só PostgreSQL**, implementado e testado; o enum nasce com um valor |
| SQL Server | fase própria: o valor `SqlServer` no enum, o adaptador em `Internal/Database/SqlServer/`, DDL, `spx`, template de `spt` e teste de integração. Acrescentar valor ao enum sobe a minor |

A propriedade das options que leva a chave é `Database`. [ADR-047]

### A idempotência

`[AUTOR]` **A idempotência é do motor, no banco, e ligada por código no catálogo.** Um cache opcional fica
na frente do banco, e o motor só o lê. Adotado do NQuantic 3.0.0 e, na forma de ligar por código, do 4.0.0. [ADR-040, ADR-054]

| | Decisão |
|---|---|
| Quem recebe a `[20]` | o código com `uses_idempotency` no catálogo; com `false`, a transação executa a cada chamada, sem ler nem gravar a chave. Sem `writes_log` não há idempotência [ADR-054] |
| Armazenamento da chave | **interno**, no banco do motor; não é porta pública |
| Quem conclui a chave | a `spx` de log, no `Confirm` e no `Cancel`, atômica com o negócio, sem reconciliação |
| O que o motor conduz | o estado 1 antes do `Execute`, pela `[20]`; o erro da falha antes do commit do `Execute`; aguardando decisão. O erro da compensação vai pela `spx` de log, no `Cancel` [ADR-053 itens 14, 15 e 18] |
| Ponto de extensão | `IBksIdempotencyCache`, em `Bks.Engine.Extensibility`, com uma operação: `FindAsync` |
| Registro | `AddBksIdempotencyCache<TCache>(critical)`; padrão não crítico |
| O motor e o cache | consulta o cache antes do banco; **nunca grava nele**. Quem aquece é um mecanismo do consumidor, fora do motor |
| O que o cache responde | só desfecho final: concluída com sucesso, concluída com erro. Pendente, aguardando e ausência vão ao banco |
| Regra do contrato | o cache pode esquecer uma chave, nunca responder diferente do banco |
| Cache não crítico que falha | segue pelo banco; a falha vai à telemetria |
| Cache crítico que falha | recusa antes de executar, com `Infrastructure` `50301`, sem tocar a chave [FEAT-idempotencia-replay-cache regra 22] |
| Exceção do cache | conta como falha, salvo o cancelamento da chamada, que é relançado [FEAT regra 16] |
| Consulta ao cache | `BksIdempotencyLookup`, com tenant, canal, chave e código da transação; o cache acha a entrada pelos quatro. Construtor público, que recusa nulo [FEAT regras 17 e 41] |
| Entrada do cache | `BksIdempotencyEntry`, por `Succeeded(transactionId, rawData)` ou `Failed(transactionId, error)` [FEAT regra 18] |
| Conformidade | suíte em código-fonte, a classe abstrata `IdempotencyCacheConformance`, em `tests/Bks.Engine.Tests/Contracts/`; quem escreve o adapter copia, herda e implementa criar, aquecer e derrubar o cache [FEAT regras 24 a 26] |

O sucesso gravado muda uma vez: o estorno automático da `[50]` crítica leva a chave a erro. Acompanhar
essa mudança é de quem aquece o cache. [ADR-030, ADR-040]

`BksIdempotencyMode`, o modo `Disabled` e o `IDistributedCache` saem com o ADR-036. [ADR-040]

`[AUTOR]` **A chave e o log respondem perguntas diferentes.** O log guarda o estado da transação, e cada
action é conferida por ele. A chave guarda só o que a chamada com aquela chave devolveu. Nenhum estado
novo entra na chave nem no log. [FEAT-idempotencia-replay-cache regra 1]

`[AUTOR]` **A chave é de quem a gera e a encaminha ao motor.** Cabe a quem a gera fazê-la imprevisível e
própria de quem a usa. O motor só a registra e confere; a chave não guarda o usuário, e o reenvio da
mesma chave por outro usuário do mesmo canal devolve a resposta da primeira chamada, depois de a
autorização liberar o código. O README do motor diz isso a quem consome. [FEAT-idempotencia-replay-cache
regra 42]

### A API de exemplo

`[AUTOR]` Um projeto de exemplo exercita à mão o que o motor expõe. [ADR-037]

| | Decisão |
|---|---|
| Projeto | `app/dotnet/samples/Bks.Engine.Sample.Api`, Minimal API, na solution `Bks.Engine.slnx` |
| Uso | **teste manual** pelo `.http` versionado ao lado do projeto, sem contêiner. O exemplo não tem teste próprio; a suíte do motor referencia o projeto dele e testa as recusas, a forma dos tipos e o `sql/` [FEAT-transacao-executor regras 110 a 114; TASK-101, Status] |
| Superfície | **só a pública**: referência por projeto ao `Bks.Engine`, sem `InternalsVisibleTo`. O que o exemplo não consegue fazer com o público é lacuna na superfície |
| Pacote | `IsPackable` falso; não é entregável, e o `pack` segue gerando um pacote só |
| Dependências | o ASP.NET Core vem pelo SDK Web; nenhum `PackageReference`. Linha própria, vazia, em `PACOTES.md` |
| Quando | nasce na FEAT de composição e sessão; toda FEAT que acrescenta superfície pública acrescenta o uso dela ao exemplo e ao `.http` |
| Banco | a conexão com o PostgreSQL local é configuração do desenvolvedor, fora do repositório |
| Forma | **mostra o uso ideal**, sem comentário, nome ou rota que diga que algo mudou; é item de DoD de toda FEAT que toca a superfície de uso [ADR-041] |
| O mínimo | uma transação que grava só com os corpos padrão e `ApplyRuleAsync`; uma com efeito depois da `spt` no `Confirm`; uma com `rehydrate`; uma consulta, transação completa sem log nem idempotência [ADR-054]; o reenvio da mesma chave; a avaliação recusando entrada inválida; um cache em memória, desligado por padrão [ADR-041] |
| Domínios | **três**, cada um num grupo de rota com o seu canal: `/wallet` — validar senha, consultar saldo, transferir entre contas; `/gym` — cadastrar aluno, consultar o treino do dia, anotar feedback; `/clinic` — agendar consulta, consultar a agenda de um médico ou de todos, cadastrar médico. As nove transações cobrem os sete usos mínimos [ADR-046] |
| SQL de domínio | tabelas, `spt` e o mais que cada domínio precisar, em `sql/` dentro da pasta da API de exemplo, **fora** do artefato de scripts do motor [ADR-046] |
| Senha | validar senha é consulta, com `writes_log` falso no catálogo: a senha não vai ao log, porque a chamada não leva o bit `Register` [ADR-054]; a `spt` compara contra hash, com `crypt` do `pgcrypto`, devolve só válido ou inválido, e nada dela entra em span [ADR-046, FEAT-transacao-executor regra 74] |
| Roteiro | o README da API de exemplo traz o ambiente: PostgreSQL local, string de conexão por user-secrets ou variável `Bks__Secrets__ConnectionString`, como subir a API e o que cada chamada do `.http` exercita; o README de `app/dotnet/` separa motor e exemplo [ADR-046] |
| Recorte | a FEAT de composição e sessão cria os três grupos com uma rota que só abre a sessão; as transações, as `spt` e as tabelas de domínio entram na FEAT de transação [ADR-046]. A 4a entrega seis das nove: as quatro consultas, cadastrar aluno, com a regra no `ApplyRuleAsync`, e cadastrar médico, com a regra na `spt` [FEAT-transacao-executor regra 73] |
| Exposição | toda recusa sai `422`, com a coleção de erros — código, natureza e mensagem, na ordem do motor —; a fonte vai só ao log, como no `DebugNqSdkAPI` [ADR-048] |
| Entrega da 4a | um `POST` por transação: `/wallet/password/validate`, `/wallet/balance`, `/gym/students`, `/gym/workout`, `/clinic/doctors` e `/clinic/schedule`. O `sql/` tem doze scripts no topo da pasta, pela ordem do nome: o `pgcrypto`, os schemas `wallet`, `gym` e `clinic`, as seis `spt`, o catálogo e a carga. Só as duas que gravam leem o `Idempotency-Key` [TASK-084, Status] |
| Recusas | a senha inválida e a conta que não existe recusam com o mesmo `62101`, sem dizer qual das duas; `62102`, conta não encontrada no saldo; `62201`, o aluno abaixo de 14 anos na data de referência, a regra do `ApplyRuleAsync`; `62202`, o dia sem treino; `62203`, o aluno sem nome; `62301`, o médico já cadastrado, nos dois pontos de regra da `spt`, com o índice único `uq_doctor_registry` na corrida; `62302`, o médico que não existe [TASK-084, Status; autor, 2026-11-24] |
| Depois da emenda | a data de referência vem do `CalendarReferenceDate`, registrado no `Program.cs`, e o `StudentExecutor` não lê o relógio; o `PasswordInput` é classe, sem a senha no texto; sem conta, a `spt` roda o `crypt` contra um hash `bf` fixo; o `confirmed` não tem padrão, e o médico tem o `CHECK` `ck_doctor_confirmed`; as `spt` seguem o template, com o `routine` no `50500`; as duas que gravam têm tipo de validação próprio [TASK-102, Status] |
| Cache da 4b | `InMemoryIdempotencyCache`, ligado por `Sample:IdempotencyCache:Enabled`, falso por padrão. O endpoint aquece o cache depois do `ExecuteAsync`, só com o sucesso: ele não distingue o erro que concluiu a chave do que a deixou em andamento, e gravar esse erro faria o cache divergir do banco. O `.http` traz o reenvio de aluno e de médico com chave fixa [FEAT-idempotencia-replay-cache regras 34 a 36; TASK-115, Status] |
| Carga | no tenant `demo`, o do `appsettings.json`: as contas `acc-001` e `acc-002`, o treino de segunda a sexta, os médicos `CRM-SP-100001` e `CRM-SP-100002` e uma consulta de cada [TASK-084, Status; autor, 2026-11-24] |
| Pendente da 4c-1 | `WALLET.PAYMENT`: a conta ganha a coluna `reserved`, e a `wallet.spt_payment` reserva no `Execute`, debita no `Confirm` e libera no `Cancel`; recusa o valor não positivo com `62103` e a conta sem saldo livre com `62104`. O registro usa `Envelope(create, rehydrate)`. As rotas são `POST /wallet/payments`, pendente e sem aquecer o cache, e `/wallet/payments/{id}/confirm` e `/cancel` [TASK-126, Resultado] |
| Etapas e avaliação da 4d | `WALLET.PAYMENT` ganha a validação `PaymentValidation`, que recusa o valor não positivo com `62106` antes do banco, e a `[50]` não crítica `PaymentNotification`, que registra no log da aplicação só o NSU e o sucesso. O código de demonstração `WALLET.PAYMENT.RECEIPT`, sobre a mesma `wallet.spt_payment`, registra a `[50]` crítica `PaymentReceipt`, que recusa com `62107` quando a entrada traz `fail_receipt`, e mostra o estorno automático de ponta a ponta. A `wallet.spt_payment` ganhou os dois ramos do `Cancel`: a pendente libera a reserva; a confirmada devolve o valor. Rotas novas: `POST /wallet/payments/evaluate`, `/wallet/receipt-payments` e `/wallet/receipt-payments/by-key`. O catálogo tem nove linhas, e o `exclusiveMinimum` saiu do `input_schema` do pagamento: o batimento confere nome e tipo, não valor, e o valor positivo fica com a validação e, como segunda barreira, com a `spt` [FEAT-validacao-posprocessamento-avaliacao regras 48 a 51; TASK-157 e TASK-159, Resultado] |
| Recuperação e estorno da 4c-2 | `WALLET.PAYMENT.REVERSAL`, registrado depois do `WALLET.PAYMENT` com `.Reverses`: a `wallet.spt_payment_reversal` lê a original do `p_context`, marca-a, devolve o valor ao saldo e recusa com `62105` a original que não é pagamento debitado. Rotas de recuperação pelo NSU e pela chave, de encerramento e de estorno; a recuperação devolve a visão enxuta `TransactionStateView`, sem o cabeçalho nem o gravado, e o corpo do estorno é `{}`. As `spt` do exemplo que gravam log ganharam a recusa `60708` [TASK-141, Resultado] |

Não substitui o critério do release, em que a solução consumidora usa o **pacote publicado**.

### A entrega 1.0.0

`[AUTOR]` **A 1.0.0 entrega de uma vez o que estava em F1 a F5**, só com PostgreSQL. O SQL Server segue
em fase própria, como minor. O recorte em FEATs continua; nenhuma parte é publicada sozinha.
[ADR-041]

**O pacote documental é item de DoD do release** [ADR-041]:

| Artefato | O que traz |
|---|---|
| `app/dotnet/README.md` | o guia de uso, cada tópico no roteiro situação → o que fazer → o que o motor faz → exemplo → limite; sem ADR, spec nem código SDD |
| `app/dotnet/ARCHITECTURE.md` | inventário de todos os tipos por namespace, o caminho de execução salto a salto, a máquina de estados, o banco e a razão de cada decisão |
| `app/dotnet/DEBUG.md` | ler o trace de uma transação; código de erro → causa → onde olhar; consultas ao log, à chave e à trilha; chave travada, compensação que falhou, procedure ausente |
| `app/dotnet/CHANGELOG.md` | o que entra, sai e quebra por versão |
| README da API de exemplo | o que cada rota e cada chamada do `.http` exercita |
| `outputs/treinamento/` | formato do NQ, enxuto: roteiro por dia em `.md` e um índice HTML, sem domínio bancário, exercícios sobre a API de exemplo |
| diagrama de arquitetura | HTML autocontido pelo `archify` |

A documentação é conferida contra o código antes de fechar: no NQ, a que se estimava boa tinha cerca de
110 afirmações divergentes. [ADR-041]

**Critérios de construção**, tirados dos achados do parecer NQ de 26/10 [ADR-041]:

| Critério | Achado NQ |
|---|---|
| caminho da sessão ao driver com no máximo sete saltos, nenhum só repassando | G01 |
| método do motor com no máximo 30 linhas; acima, justificativa no `ARCHITECTURE.md` | G02, G08, G10 |
| nenhum `bool` de modo atravessando assinaturas: valor nomeado | G11 |
| o runner devolve o estado da `spt` com o resultado; o TXC é somente leitura e não carrega retorno | G07, G11 |
| conversão por `object` só num método nomeado, com guarda de tipo | G05 |
| nenhum ramo de produção só para teste | G03 |
| o batimento de contrato é testado contra o serializador do motor | G13 |
| integração com PostgreSQL real por Testcontainers para todo adaptador e toda `spx` | P14, G14 |
| lista aprovada da superfície pública, conferida por teste; documentação XML em todo membro público | CHANGELOG NQ |

**O recorte em FEATs** [PRD v10 § 9, ADR-047]: guardas → composição e sessão → esquema SQL → transação
→ telemetria → publicação e documentação. O registro tipado, a autorização e a cifra ficam na FEAT de
transação, junto do executor, sem tipo-casca antes.

**A publicação** [ADR-045, ADR-065]: o pacote vai ao GitHub Packages; os scripts de
`app/sql/postgresql/` saem num arquivo compactado anexado à mesma release do GitHub, com a mesma versão, e
trazem `migrations/`, só acrescentadas, registradas em `bks.schema_version` e aplicadas pelo consumidor.
O 1.0.0 foi publicado assim em 2026-12-15, com os artefatos gerados localmente a partir da tag; a pipeline
`.gitlab-ci.yml` ficou sem uso, e a próxima versão precisa de uma pipeline do GitHub Actions. [ADR-065]

**O release fecha com o `/bks:maintainability`**, mesma rubrica do parecer NQ. Meta: 85 ou mais.
[ADR-041] No 1.0.0 a meta não foi atingida: motor 82,0, API de exemplo 74,5 e SQL 77,0, todos na faixa Bom
e sem premissa violada. O autor aceitou fechar corrigindo só o cancelamento na abertura da sessão; o resto
dos backlogs vai para uma 1.0.x. [avaliação de 2026-12-14; STATUS.md, decisão de 2026-12-15]

---

## Usuários

O consumidor do motor é **o próprio time de desenvolvimento**, não um usuário final. Duas formas de
uso, ambas de primeira classe: [ADR-001, ADR-039]

| Consumidor | Sessão | Origem da identidade |
|---|---|---|
| **API HTTP** | uma por requisição, `await using` | header da requisição |
| **Worker / daemon** | uma por unidade de trabalho, `await using` | o cabeçalho que o Worker monta; o `UserId` é o próprio serviço |

A sessão abre um escopo do contêiner, e o executor e as etapas vivem nele. O escopo da sessão não é o
da requisição HTTP: o dado da requisição entra pelo cabeçalho ou pela entrada, o que vale igual para API
e Worker. [ADR-039]

> Pela persona do NQ 3.0.0, o leitor do código e da documentação é o **desenvolvedor pleno** (3 a 5
> anos). É a régua do README, do treinamento e do parecer de fechamento. [ADR-041]

`[AUTOR]` Com a regra de negócio na aplicação e os steps no motor, o consumidor pode implementar
API, serviço ou qualquer aplicação — síncrona ou assíncrona, **inclusive baseada em SEDA**. O motor
não presume o modelo de hospedagem. [STEPS-E-ACTIONS.md §2]

---

## Escopo

### Dentro

- **Componente .NET 10: um assembly e um pacote, `Bks.Engine`** [ADR-033, ADR-034]
- **Banco escolhido por chave nas options**, PostgreSQL padrão e único da F1, com o adaptador interno
  ao assembly; o adaptador da API-ACL, quando existir, também entra no mesmo assembly [ADR-033,
  ADR-035]
- **Scripts de banco**, em **PostgreSQL**, no schema `bks`: log de negócio, chave de idempotência e
  trilha, catálogo de transações, `spx` e `fcn` auxiliares e o **template de `spt` normativo** — o motor
  é um combo de biblioteca **mais** scripts [ADR-002, ADR-015, ADR-016, ADR-049]
- Pipeline de quatro etapas de ordem fixa, precedido da autorização [ADR-003, ADR-017, ADR-043]
- Contrato fixo de `spt`: assinatura única para toda transação do sistema [ADR-002]
- Registro tipado por código, catálogo de transações e contrato permanente conferido por JSON Schema
  [ADR-014, ADR-039]
- **Executor obrigatório**, uma base só, que conduz a cadeia de actions de toda transação, gravação ou
  consulta [ADR-039, ADR-054]
- Modos de execução: completo em duas fases, **Evaluate** e pendente com decisão posterior [ADR-014,
  ADR-039, ADR-042]
- Portas de identidade, autorização, segredo e cifra; o adaptador padrão é "host confiável"
  [ADR-017, ADR-038]
- Máquina de estados da transação, com recuperação, encerramento da chave presa e estorno como
  operações do motor [ADR-003, ADR-062]
- Idempotência ligada por código no catálogo, no banco, com um cache opcional só lido pelo motor
  [ADR-003, ADR-004, ADR-040, ADR-054]
- **Pacote documental** — README de uso, ARCHITECTURE, DEBUG, CHANGELOG e treinamento [ADR-041]
- Registro durável em três tabelas — log de negócio, chave de idempotência e trilha —, sem journal separado [ADR-003, ADR-049]
- Observabilidade por OpenTelemetry, com `TraceId` e `SpanId` no contrato; spans e quatro métricas
  emitidos pelo motor, e telemetria composta a pedido do cliente (§ Telemetria) [ARQUITETURA.md;
  ADR-020]
- **Vocabulário normativo com guardas executáveis** [VOCABULARIO-E-GUARDAS.md]

### Fora

| O que | Por que |
|---|---|
| Host, interface, ponto de entrada de produção | é componente, não aplicação [CLAUDE.md]. A API de exemplo é exceção nomeada: teste manual, fora do pacote (§ A API de exemplo) [ADR-037] |
| **HTTP no núcleo** | o núcleo não faz HTTP de negócio; quem expõe decide o status pelo `Type` do erro. O único HTTP de negócio do projeto é o adaptador da API-ACL, numa área própria do assembly, confinada pela guarda [ADR-033]. O exportador OTLP da telemetria é **exceção nomeada**: transporte do SDK de telemetria, nunca chamado pelo código do motor (§ Telemetria) [COLECAO-DE-ERROS.md, 2ª rodada; ADR-017; ADR-020] |
| ORM, SQL ad-hoc | procedure-only é premissa do processo transacional, e com o runner interno vale por construção: nenhuma porta pública leva a conexão [ADR-002, ADR-039] |
| Runner do consumidor | o runner é interno [ADR-039] |
| Gravação no cache de idempotência e aquecimento dele | o motor só lê o cache; aquecer é do consumidor [ADR-040] |
| Opção de sessão ou de options que desligue a idempotência | a `[20]` é decidida por código, na coluna `uses_idempotency` do catálogo [ADR-054] |
| Adaptador de cofre de credencial | a porta de segredo existe; a fonte entregue é a configuração do host. Conjur e similares ficam fora [ADR-001, ADR-017] |
| Identity provider específico (Keycloak, CyberArk) e validação JWT própria | a identidade chega pela porta; quem valida token é o host ou a futura API-ACL [ADR-017] |
| Licença, HSM, SQLCLR | do NQuantic, sem papel aqui [ADR-014, ADR-017] |
| Objetos `spi` (integração) e `spc` (carga) | só `spt`, `spx` e `fcn` [ADR-015] |
| Publicação de evento (broker) | não é decisão do motor; o consumidor tem o log de negócio e publica no próprio host [ADR-002, ADR-049] |
| Scheduler / varredura de transação órfã | o motor entrega a recuperação e o encerramento; a varredura, o prazo de pendência e a consulta de transações em aberto são do host [ADR-003; FEAT-recuperacao-estorno, Fora de escopo] |
| Estorno no modo pendente e estorno parcial | o estorno roda só no modo completo; o valor parcial é regra da `spt` de estorno [ADR-062 item 3; FEAT-recuperacao-estorno, Fora de escopo] |
| Recuperação em lote e listagem por filtro | a recuperação acha uma transação por vez, pelo NSU ou pela chave [FEAT-recuperacao-estorno, Fora de escopo] |
| Data contábil, agência e posto como identidade | a identidade é o NSU no tenant; quem usa esses campos os guarda no `Context` [ADR-062 item 1] |
| Regra de negócio **do motor** | o motor não traz regra; a do consumidor roda na aplicação **e/ou** na `spt` (§ O papel da `spt`) [ADR-004, PAPEL-DA-SPT-E-ERROS.md §1, ADR-014] |
| **Regra de negócio dentro da base do executor** | a base conduz a cadeia; a regra é o `ApplyRuleAsync` do consumidor ou, com `rule_in_spt`, da `spt` [ADR-039, ADR-054] |
| **Política de exposição de erro** | liberdade total do cliente [COLECAO-DE-ERROS.md §9] |
| Montagem do response | acontece no adapter, fora do pipeline [ADR-004] |
| Modelos de domínio prontos | não há estrutura bancária aqui [ADR-004] |
| Vocabulário e hierarquia de agência bancária | sai inteiro; quem tiver põe no payload [ADR-004] |
| Implementação do provedor de data de referência | a porta é declarada, a implementação é do consumidor [ADR-001] |
| **Go** | revogado; o motor é só .NET 10 [ADR-034] |
| **SQL Server na F1** | entra em fase própria, pela chave de banco [ADR-035] |
| Banco por transação | um banco por motor [ADR-035] |

---

## Steps — a padronização do fluxo

`[AUTOR]` Os steps são a maneira de **uniformizar e padronizar a construção de um fluxo
transacional**, e são o lugar onde a regra de negócio do consumidor roda. O motor já entrega o
esqueleto — pré-processamento, processamento e pós-processamento — e acrescenta dois steps
específicos. [STEPS-E-ACTIONS.md §2]

**Quatro etapas de ordem fixa: `[10]` → `[20]` → `[40]` → `[50]`.** O consumidor não reordena, só
decide se registra as opcionais. A `[30] PreProcessing` saiu: o enriquecimento por leitura vai no
`ValidateAsync` do executor, e os números não mudam porque nomeiam o span `step.{Order}`. [ADR-003,
ADR-043]

| # | Etapa | Obrigatória | Papel |
|---|---|---|---|
| `[10]` | Validation | não | **validação pura da entrada**: regras mínimas de acionamento. Não lê o banco nem chama sistema externo, porque roda também na avaliação. Roda depois do contrato e antes da `[20]`; a recusa não grava chave, log nem trilha, e devolve a coleção do consumidor com origem `Application`. A transformação do DTO de consumo para a entrada da transação é da fábrica do envelope [ADR-039; FEAT-validacao-posprocessamento-avaliacao regras 3 a 7] |
| `[20]` | Idempotency | **sim** no código com `uses_idempotency`; não existe sem ela [ADR-054] | guarda de replay: diminuir o custo de processar mensagem repetida. Achou a chave, encerra o pipeline. Grava a chave em 1 antes do `Execute`; a chave concluída devolve a resposta da primeira chamada, a em andamento recusa com `40010` [ADR-040, ADR-053, FEAT-idempotencia-replay-cache] |
| `[40]` | Processing | **sim** | **dar sentido à transação na camada de negócio**: é o executor. Único ponto de escrita; a base conduz `Validate → regra → Execute → Confirm`, com o `Cancel` no desvio; a regra é o `ApplyRuleAsync` ou, com `rule_in_spt`, a `spt` [ADR-039, ADR-054] |
| `[50]` | PostProcessing | não | (a) conclusão de alguma perna, quando se deseja two-phase commit em arquitetura baseada em eventos; (b) difundir algo que deva ser informado a partir do processamento. **Roda sempre que o executor foi chamado, também em falha**; não roda quando o pipeline parou antes dele nem no reenvio respondido pela chave ou pelo cache [FEAT-validacao-posprocessamento-avaliacao regra 4] |

`[AUTOR]` **A regra de negócio não mora num step só.** Pode ser feita em etapas sobrescritas de
validação e pré-processamento, ou durante o próprio processamento. Os steps ordenam; não prescrevem
em qual deles a regra cabe. [STEPS-E-ACTIONS.md §2]

`[50]` **não monta resposta** — a montagem acontece no adapter, fora do pipeline. [ADR-004]

**A `[50]` é crítica ou não crítica.** `[AUTOR]` O consumidor declara no registro da transação, em
`.PostProcessing<T>(critical)`, **sem padrão**: escreve `critical: true` ou `critical: false`. Vale no
`Execute`, no `ReverseAsync` e nas duas decisões da pendente. A criticidade é do consumidor, e é ele quem
a revisa: se estava errada, declara a `[50]` não crítica. Adotado como no NQuantic. A v27 dizia "o padrão
é não crítica"; a 4d tirou o padrão. [ADR-024, ADR-063; FEAT-validacao-posprocessamento-avaliacao regra 9
e decisão do autor de 2026-12-10]

| `[50]` | Execução | Quando falha |
|---|---|---|
| não crítica | **em segundo plano**: a resposta sai no fim do `[40]`. O disparo abre um escopo de injeção de dependência próprio, resolve nele o tipo da `[50]` e o descarta no fim; não usa a conexão da sessão e não decide a pendente | o cliente já recebeu o desfecho do `[40]`; a falha, ou a exceção, fica só no span, e nada é gravado na chave nem no log. O motor não garante que ela termine quando o processo para [ADR-064 item 2] |
| crítica | **síncrona**, na mesma sessão: a resposta só sai depois dela | depois de o `[40]` confirmar, o motor **estorna automaticamente** e devolve a coleção da `[50]` seguida de `50205`, `CriticalPostProcessingFailed`, `Infrastructure`, origem `Engine`: "o pós-processamento crítico falhou e a transação foi desfeita". Se o desfazer falha, entra `50204` no fim, e a transação fica `CompensationFailed` [ADR-063; FEAT regra 20] |

**O crítico em cada caso.** [ADR-064 itens 3 e 4; FEAT-validacao-posprocessamento-avaliacao regras 16 a 19]

| Executor | Falha do crítico |
|---|---|
| em falha | nada a desfazer: a resposta é a coleção do executor seguida da da `[50]` |
| sucesso no modo completo — `ExecuteAsync`, `ReverseAsync`, `ConfirmPendingAsync` | estorno automático da confirmada |
| sucesso no modo pendente | o cancelamento comum, com o estado esperado `Executed`, e a transação termina `Cancelled`; se a `[50]` já tinha confirmado pela decisão, vale o estorno automático |
| `CancelPendingAsync` | nada a desfazer: a resposta é o resultado do cancelamento seguido da coleção da `[50]` |

**A falha da `[50]`** é a coleção de erros que ela devolve, ou `50002` quando ela lança. Nos dois casos,
o span `step.50` é marcado. Só o cancelamento do token da chamada sobe. A `OperationCanceledException` que
não vem dele, como o tempo limite de um cliente HTTP dentro da `[50]`, é falha da etapa; na crítica, leva
ao estorno automático. [FEAT regra 10; commit `f01428e`]

- **O estorno automático não abre transação de estorno.** `[AUTOR]` O motor chama o `CancelAsync` do
  executor com a causa `50205`, sobre a mesma transação, e passa à `spt` `p_expected_status` igual a
  `Confirmed` e `p_target_status` igual a `Reversed`; ela termina `Reversed` sem referência (§ Recuperação
  e estorno). Passa pelo mesmo caminho da compensação, no gateway das actions, com o estado esperado como
  dado da chamada. Se o estorno falha, vale a regra de toda compensação: `CompensationFailed`. [ADR-030,
  ADR-063; FEAT regras 21 e 46]
- **Sucesso da `[50]` não apaga falha do `[40]`**, e falha do `[40]` não tem o que estornar.
- O booleano obrigatório do registro torna impossível declarar a crítica como desacoplada; a v27 tratava o
  caso como falha de composição. Registrar duas vezes a `[10]` ou a `[50]` recusa na subida, com
  `BksCompositionException` nomeando o código. [FEAT regras 7 e 9]

**A crítica decide a pendente na mesma requisição.** `[AUTOR]` `BksPendingDecision<TOut>` expõe
`ConfirmAsync(ct)` e `CancelAsync(cause, ct)`, que chamam a ação do executor como a decisão posterior. É o
commit em duas fases da arquitetura por eventos: a perna externa concluiu, e a pendente é decidida. Só
decide a crítica, no `ExecutePendingAsync`, com o executor em sucesso, e uma vez; fora disso, ou numa
segunda chamada, recusa com `40014`, `PendingDecisionNotAllowed`, sem chamar a `spt`. Quando ela decide, a
resposta é a da decisão; sem decisão, a pendente segue aguardando. [ADR-064 item 1;
FEAT-validacao-posprocessamento-avaliacao regras 29 a 32]

`[AUTOR]` **A telemetria e as funções comuns são do próprio step, não do consumidor.** O step base
abre o span, mede, captura erro e fecha — quem escreve um step de negócio não escreve instrumentação
de tracing. [REGISTRO-IMPLICITO-NA-ACTION.md §2]

**As bases de etapa.** `[AUTOR]` Uma base pública por etapa do consumidor; a ordem e as actions
permitidas são fixas nela, não declaradas. [ADR-044]

| Base pública | Etapa | Registro | Actions |
|---|---|---|---|
| `BksValidationStep<TIn>` | `[10]` | `.Validation<T>()` | nenhuma — validação pura [ADR-039] |
| `BksPostProcessingStep<TEnvelope, TOut>` | `[50]` | `.PostProcessing<T>(critical)` | `Confirm`, `Cancel`, pela `BksPendingDecision<TOut>` |

O consumidor implementa `ValidateAsync(TIn input, ct)` na `[10]` e `ProcessAsync(envelope, outcome,
decision, ct)` na `[50]`; as duas devolvem `BksResult<bool>`. O `outcome` é o resultado do executor,
sucesso ou falha, com o `TransactionSeqLogId`. Entregues na 4d. [FEAT-validacao-posprocessamento-avaliacao
regras 5 e 8; TASK-146, Resultado]

A `[20]` é do motor, sem base pública; consulta a chave por `bks.fcn_idempotency` e a registra em 1 por
`bks.spx_idempotency` [ADR-053]. A `[40]` é o executor, a
única irrestrita (§ O executor). O span de cada etapa é aberto pelo
pipeline, pelo `PipelineStep` interno, em volta da chamada: ele abre `step.{Order}` e o marca em erro se a
etapa não fecha com sucesso. As duas bases públicas, `BksValidationStep<TIn>` e
`BksPostProcessingStep<TEnvelope, TOut>`, não derivam de base comum. O tipo de cada uma impede registrar a
etapa no lugar errado. [ADR-014, ADR-044; `Internal/Pipeline/PipelineStep.cs`]

### A autorização precede o pipeline

`[AUTOR]` Antes do `[10]`, o motor consulta o `IBksAuthorizer`: a identidade da sessão pode executar o
código X, no canal Y, com a action Z? É **pré-condição fixa**, não step do consumidor — o consumidor
não a reordena nem a desliga. Com o adaptador padrão "host confiável", a resposta é sempre sim.
[ADR-017]

**A assinatura.** `AuthorizeAsync(identity, transactionCode, action, ct)` devolve `BksResult<bool>` e
recebe a máscara pedida, `7` no modo completo, no lugar do contexto da transação. Roda antes do
catálogo, sem tocar no banco. A recusa sai `Security` `70002`, qualquer que seja o motivo, que vai só
ao span. O registro é por `AddBksAuthorizer<T>()`. [ADR-053 itens 5 e 17, FEAT-transacao-executor
regra 63]

### O que "transação" quer dizer neste projeto

`[AUTOR]` Quando o material diz **a transação**, refere-se ao **handler de tratamento para um tipo
de transação** — não a uma instância de execução nem à transação de banco. É a unidade que o
consumidor escreve ao implementar um tipo transacional sobre o motor. [STEPS-E-ACTIONS.md §2]

O termo é sobrecarregado e os três sentidos convivem: a linha de `bks.business_log` é o registro da
transação, `BEGIN TRAN` é a transação ACID, e o handler é a terceira coisa. [ADR-049]

### Por que `[20]` não é redundante com a guarda da `spt`

São duas proteções distintas: a etapa `[20]` é guarda de **replay** (resposta já existe, devolve e
encerra); o `UPDATE` com guarda de status é trava de **concorrência**. Sem `[20]`, o request
duplicado atravessaria todo o pipeline para só descobrir no banco que já existe — o ganho aparece
justamente em retry em massa, quando o sistema já está sob pressão. [ARQUITETURA.md]

**Request duplicado com a primeira execução ainda em curso devolve erro de execução em andamento.**
Não há resposta a repetir ainda. Espera embutida no motor foi recusada — segurar thread dentro de
biblioteca é o tipo de comportamento que ninguém consegue ajustar depois. [ARQUITETURA.md] Desde a 4b,
esse caso é a recusa `40010`, `ExecutionInProgress`. Duas requisições simultâneas que leem a chave ausente
ao mesmo tempo seguem com `40008`: a `spx_idempotency` devolve `p_rows = 0` à segunda. [ADR-053 item 20,
FEAT-idempotencia-replay-cache regras 8 e 9]

---

## Actions — o fluxo como o banco o entende

`[AUTOR]` O controle ACID transacional fica no banco, por stored procedure. As actions são a relação
direta disso: cada action é uma **perna do fluxo persistida**. O SPA2 é o precedente — um motor de
controle de máquina de estados em que cada estado é gerado por uma ação nas procedures de transação.
[STEPS-E-ACTIONS.md §3, docs/input/research/]

As actions permitem criar **perna de persistência** para fluxo iniciado (`Execute`), **conclusão de
sucesso** (`Confirm`) e **perna de cancelamento**, com regras de compensação do que já foi efetivado
(`Cancel`). Daí decorrem a guarda de chamada por action, a capacidade de recuperar o estado anterior
ao efetivado, e a chamada de cancelamento de um estado.

### Valores e combinação

`Validate = 1 · Execute = 2 · Confirm = 4 · Cancel = 8` — tipo bitmask. [ADR-003, ADR-007]

- `Execute`, `Confirm` e `Cancel` são **transicionadoras**
- **`Register` não está na API pública.** O motor liga o bit `16` ao montar `p_action` no `Execute`, no
  `Confirm` e no `Cancel` do código com `writes_log` no catálogo; sem ela, a `spt` recebe só a action.
  O `Validate` nunca leva o bit. O template segue testando `p_action & c_register` [ADR-007, ADR-054]
- **A `spt` que persiste recusa a chamada sem o bit.** Ela declara `c_persists := true`; com o bit
  desligado numa transicionadora, devolve `Infrastructure` `50600` e não grava nada. A `spt` de
  consulta declara `false`. `Validate` sozinho não persiste e passa [ADR-054, FEAT-esquema-sql regra 21]
- `Validate` combina com uma transicionadora, ou vai sozinho. `Validate` sozinho não registra;
  `Validate | Execute` registra porque `Execute` registra. O NQ 3.2.0 não liga o bit quando o `Validar`
  vem junto; aqui a regra do ADR-007 fica [ADR-007, ADOCAO-NQUANTIC-V3-2.md]
- **nunca duas transicionadoras** na mesma chamada
- o motor é **sempre two-phase**: `Execute` deixa em `Executed`; `Confirm` leva a `Confirmed`
- **action não implementada é no-op**, não erro

### Quem encadeia as actions

`[AUTOR]` **A base do executor, não o cliente.** [ADR-039]

```
IBksSession.ExecuteAsync(code, input, idempotencyKey?)
  └── [40] executor (base única do motor)
        ValidateAsync(envelope, query)   → spt Validate; traz os dados
        ApplyRuleAsync(...)              → a regra da aplicação; abstract; não é chamado com rule_in_spt
        ExecuteAsync(envelope, persist)  → spt Execute
        sucesso → ConfirmAsync(envelope, persist) → spt Confirm
        falha depois do Execute → a base chama CancelAsync(envelope, persist) → spt Cancel
```

Cada ação chama **a `spt` da própria action, uma vez**: a segunda chamada é recusada. O cliente vê
uma chamada só. Até a v12 o cliente encadeava, e `[40]` chamava uma action por vez (ADR-011,
superseded).

### Compensação é nova alteração, não desfazimento

`[AUTOR]` Um dado já alterado e commitado não se desfaz. Guarda-se a chamada que o alterou e,
conhecendo a informação anterior, chama-se de novo para alterar **como se desfizesse** — na verdade
é uma nova alteração. [STEPS-E-ACTIONS.md §3]

Exemplo canônico: transação de débito de 100. No cancelamento, sabendo que o valor é 100 e que a
transação é de débito, o desfazimento **credita** 100.

Quem dispara é a base do executor, que chama o `CancelAsync`. Como compensar continua livre: no bloco
`Cancel` da `spt`, ou no `CancelAsync` do executor, antes ou depois da chamada à `spt`. [ADR-039]

**O mesmo mecanismo serve estorno.** Estornando um débito concluído: sabe-se que saiu valor; sendo
estorno, retorna-se o mesmo valor, **grava-se esta nova transação de estorno** e marca-se a concluída
como estornada, **com a chave da transação de estorno** — referência cruzada, para haver rastro.

---

## Registro, catálogo e contrato

Adotado do NQuantic (ADR-019, 021, 027, 029 e 031 NQ) [ADR-014], na forma do 3.0.0 (ADR-079 a 082
NQ) [ADR-039].

### Registro por código

O consumidor registra cada tipo de transação **por código**, num builder tipado. Quem chama só vê
`ExecuteAsync(code, input, idempotencyKey, ct)`, com a chave opcional; o envelope fica escondido. [ADR-039,
ADR-053, ADR-054]

```csharp
builder.Services
    .AddBksEngine(builder.Configuration.GetSection("Bks").Get<BksEngineOptions>()!)
    .AddBksTransaction<CreateOrderInput, CreateOrderEnvelope, CreateOrderOutput>(
        "ORDER.CREATE", order => order
            .Envelope((seed, input) => new CreateOrderEnvelope(seed, input))
            .Executor<CreateOrderExecutor>()
            .Validation<CreateOrderValidationStep>()
            .PostProcessing<OrderCreatedNotificationStep>(critical: false));
```

| | Decisão |
|---|---|
| Builder | `BksTransactionBuilder<TIn, TEnvelope, TOut>`, em `Bks.Engine.Hosting` |
| Envelope | `.Envelope(create)` obrigatório: `(seed, input) => envelope`, pura. `.Envelope(create, rehydrate)` quando o gravado difere do request; `rehydrate` que devolve nulo recusa a decisão sem chamar a `spt`. Depois de qualquer das duas, o motor repõe a saída e o estado. **Não há mapeador** |
| Executor | `.Executor<T>()` obrigatório, registrado `Scoped`: uma instância por sessão. O catálogo, não o tipo, decide log, `[20]` e onde mora a regra [ADR-053, ADR-054] |
| Etapas | `.Validation<T>()` e `.PostProcessing<T>(critical)`, opcionais |
| Dependências | o executor e as etapas são resolvidos por tipo, do escopo da sessão; as portas da aplicação — antifraude, registro de incidente — entram pelo construtor, com o tempo de vida que o host registrou, `Scoped` e `HttpClient` tipado inclusive |
| Composição errada | falta envelope, falta executor ou código repetido: `BksCompositionException` na subida, com o código. É erro de programação; não fere o Result Pattern |
| Estorno | `.Reverses(code)` liga o código de estorno ao código que ele desfaz. A composição recusa na subida, com `BksCompositionException` nomeando o código de estorno, a ligação a código não registrado, a outro estorno ou a si mesmo; por isso o original é registrado antes do estorno. Dois estornos para o mesmo original compõem [FEAT-recuperacao-estorno regras 26 e 27; TASK-140, Resultado] |

O consumidor escreve tipos, não fábricas `Func<IServiceProvider, T>`; o ADR-028 está superseded.

### O executor

`[AUTOR]` **Uma base só.** Adotado do NQuantic 4.0.0, que juntou as duas. A consulta deriva da mesma base,
com `ApplyRuleAsync` que pode só devolver o que o `Validate` trouxe; o executor direto saiu. [ADR-039,
ADR-054]

| Tipo | Para |
|---|---|
| `BksExecutor<TEnvelope, TOut>` | âncora da restrição de `.Executor<T>()`, construtor `private protected`; o consumidor não a estende direto |
| `BksTransactionalExecutor<TEnvelope, TValidation, TOut>` | toda transação, gravação ou consulta |

**Toda transação percorre `Validate`, regra, `Execute` e `Confirm`, ou `Cancel` quando falha.** Na `spt`
de consulta, o `Confirm` e o `Cancel` não fazem nada além do que o log pedir, e a consulta passa de uma
ida ao banco para três. A exceção ou a falha depois do `Execute` é compensada em toda transação,
consulta inclusive. [ADR-054 itens 2 e 3]

**Cada ação recebe a chamada à `spt`.** `ValidateAsync`, `ExecuteAsync`,
`ConfirmAsync` e `CancelAsync` são `virtual` e recebem um `BksSptCall<T>` amarrado à action delas; o
corpo padrão é chamá-lo. **Só `ApplyRuleAsync` é `abstract`.** A base guarda em tempo de execução:

- o `BksSptCall<T>` só chama a `spt` da própria action; a segunda chamada é recusada;
- ação transicionadora que devolve sucesso sem chamar a `spt` vira erro tipado;
- ordem, `try` e compensação ficam privados na base;
- `RecoverAsync` é do motor;
- o dado externo que a `spt` precisa gravar entra pelo envelope.

**O catálogo separa consulta de gravação no banco.** `[AUTOR]` Três colunas por código decidem o que o
tipo do executor decidia, lidas na mesma consulta do catálogo. [ADR-054 itens 4 a 12]

| Coluna | Com `true` | Com `false` |
|---|---|---|
| `writes_log` | o motor liga o bit `Register` no `Execute`, no `Confirm` e no `Cancel` | a `spt` recebe só a action; o `TransactionSeqLogId` sai nulo no resultado |
| `uses_idempotency` | a chave é obrigatória e passa pela `[20]` | sem `[20]`; a chave informada não é lida nem gravada |
| `rule_in_spt` | o motor não chama o `ApplyRuleAsync` e avisa a `spt` pelo `p_context`; a `spt` aplica a regra no `Validate` e no `Execute` | a regra é do `ApplyRuleAsync` |

- **Sem log não há idempotência:** a restrição `ck_transaction_catalog_idempotency_requires_log` exige
  `writes_log OR NOT uses_idempotency`.
- **As três são `NOT NULL` sem padrão.** Esquecer uma é erro na carga do catálogo. O padrão `true` do
  NQuantic foi recusado, porque a consulta esquecida gravaria log e devolveria resposta guardada. O
  padrão `false` também, porque a idempotência esquecida passaria em silêncio.
- **O modo pendente exige `writes_log`**, porque a decisão acha a transação pelo log. Sem ele, recusa
  com `40011`, `OperationRequiresLog`, que vale também para a recuperação, o encerramento e o estorno
  [FEAT-recuperacao-estorno regra 39].
- **A guarda `c_persists` segue:** a `spt` que grava recusa com `50600` a chamada sem o bit. O caso
  inverso, uma consulta de dado sensível com `writes_log` ligado, não tem guarda no motor; a revisão do
  catálogo é de quem o preenche.
- **A transação que existe nos dois modos**, dois códigos sobre a mesma `spt`, tem teste de paridade: os
  mesmos cenários pelos dois códigos, com o mesmo desfecho.

**O efeito depois da `spt` não muda o resultado.** `[AUTOR]` O que a ação faz depois de a `spt` do
`Confirm` confirmar vai ao span se falhar, e a resposta é sucesso — só um estorno desfaz a confirmada.
Depois da `spt` do `Cancel`, a resposta é a falha que motivou a compensação. Exceção e cancelamento da
chamada incluídos. É a regra do ADR-029, aplicada ao corpo da ação no lugar dos ganchos `OnConfirmed`
e `OnCancelled`, que saem. O NQ 3.0.0 deixa esse caso só em contrato de comentário, e o aviso que lança
no Confirmar desfaz a confirmada (G12 do parecer NQ). [ADR-029, ADR-039]

### Catálogo de transações

Tabela do motor, `bks.transaction_catalog`, com **código, versão, `spt`, contrato de entrada,
contrato de resposta, ativo, tempo limite e as colunas `writes_log`, `uses_idempotency` e
`rule_in_spt`**. Chave `(transaction_code, version)` e uma linha ativa por
código, por índice único parcial. O consumidor a preenche. É lida **por transação, sem cache** — o
motor não guarda estado entre requisições (ADR-012 NQ) —, por `SELECT` inline no adaptador: a única
leitura fora de rotina; toda escrita do motor continua por procedure. [ADR-049, FEAT-esquema-sql
regra 8]

As colunas `writes_log`, `uses_idempotency` e `rule_in_spt` decidem o bit `Register`, a `[20]` e onde
mora a regra (§ O executor). Até a v18 o tipo do executor decidia, e o ADR-050 recusava coluna de log;
o ADR-054 o substituiu. O `spt_name` é conferido no formato antes da chamada; fora dele, `50102`.
[ADR-053, ADR-054]

**O tempo limite da `spt` é por transação.** `[AUTOR]` Coluna `timeout_seconds`, `integer not null
default 30`; `0` é sem limite, para processamento em lote. O motor aplica o valor ao comando da `spt`
em toda action da transação; o valor não aparece na superfície pública. [ADR-039]

**O mesmo `timeout_seconds` mede a chave presa.** Sem linha no log, a chave em andamento além dele é
apurada como `ExecutionUnknown`, com a idade medida no banco; com zero, nunca. A v26 dava esse papel ao
`ExecutionTimeout` das options (ADR-085 NQ). [FEAT-recuperacao-estorno regra 12; TASK-136, Instrução]

**A option `BksEngineOptions.ExecutionTimeout` saiu.** `[AUTOR]` Ela seguia validada na composição e
citada no README sem efeito na apuração. Saiu das options, da validação da composição, dos testes e do
README, sem subir a major, porque o pacote não foi publicado. O tempo limite é só o do catálogo, por
código. [decisão do autor em 2026-12-08; FEAT-validacao-posprocessamento-avaliacao regra 42; TASK-144,
Resultado]

### Contrato permanente

- **O contrato é fixo por código.** Contrato novo exige código novo. A versão só memoiza a
  conferência; não decide a reidratação de transação antiga.
- **O JSON Schema confere a mensagem, não o envelope:** o `input_schema` confere o payload que vai à
  `spt`, e o `output_schema`, o `p_payload_out`. A saída fora do contrato depois do `Execute` compensa;
  depois do `Confirm`, devolve `50107` com o `TransactionSeqLogId`, porque a confirmada não se desfaz.
  [ADR-053 itens 8 e 16]
- A conferência roda na composição e é memoizada por (código, versão, tipo).
- O batimento usa o nome que o serializador do motor escreve, `[JsonPropertyName]` incluído, e é
  testado contra o próprio serializador (G13 NQ). [ADR-039, ADR-041]
- Pacote: `NJsonSchema` 11.6.1, licença MIT, confinado a `Internal/Contract/`, com os schemas em
  draft-07. O `JsonSchema.Net` saiu, porque o binário publicado exige taxa de manutenção. O
  `NJsonSchema` traz o `Newtonsoft.Json` por transitividade. [ADR-053 itens 3 e 13, PACOTES.md]

### Ações no envelope e runner interno

O envelope expõe `Validate`, `Execute`, `Confirm` e `Cancel`, e diz a mensagem de cada uma:
`ToInputMessage`, `ToConfirmMessage` e `ToCancelMessage` devolvem **`BksActionMessage`**, selado,
criado por `BksActionMessage.From(body)`. O motor serializa uma vez, com as opções dele, e o mesmo JSON
vai à `spt` e ao log. `From` recusa `string` e o próprio envelope. [ADR-039]

`From` é genérico, `From<T>(T body)` com `T : notnull`, e não expõe `object` na superfície; as chamadas
existentes compilam sem mudança, pela inferência. As guardas contra texto e contra o envelope seguem dentro
do método, e o corpo fica guardado como `object` num membro `internal`, porque o batimento contra o
`input_schema` confere o tipo em tempo de execução. A 4a entregou `From(object)`; a emenda o trocou pelo
`From<T>`, no código e na lista aprovada. [ADR-058 itens 2 e 3; TASK-094, Status]

A exceção é o `ToConfirmMessage` padrão: ele passa a saída de `TOut`, sem restrição, e a chamada a
`From<T>` geraria o aviso `CS8714`, que o build trata como erro. O padrão usa uma fábrica `internal` não
genérica, com as mesmas recusas, e o `TOut` do envelope não ganha restrição. [FEAT-transacao-executor
regra 89]

```csharp
public override BksActionMessage ToInputMessage() =>
    BksActionMessage.From(new { CustomerId, Items, Total });
```

Quem executa as actions é o **runner, interno**. NSU, gravação do log e leitura do estado são sempre
do motor. O procedure-only do ADR-002 vale por construção: nenhuma porta pública leva a conexão.
Supersede a porta de runner trocável do ADR-014 e do ADR-035. [ADR-039]

### Modos de execução

`[AUTOR]` **Três modos, como no NQ 3.0.0** — completo, pendente e avaliação —, mais as duas decisões e o
estorno, cada um com o seu valor em `BksExecutionMode`. [ADR-039, ADR-042, ADR-062, ADR-064]

| Rota em `IBksSession` | Modo | Etapas | Persiste |
|---|---|---|---|
| `ExecuteAsync` | `Complete` | contrato → `[10]` → `[20]` → executor (`Validate → regra → Execute → Confirm`) → `[50]` | sim |
| `ExecutePendingAsync` | `Pending` | contrato → `[10]` → `[20]` → executor, que para depois do `Execute` → `[50]` | sim, e a chave aguarda a decisão |
| `EvaluateAsync` | `Evaluate` | contrato → `[10]` → `Validate` da `spt` e regra | **nada**, nem consome a chave; sem `[20]` nem `[50]`. Devolve `BksResult<bool>` |
| `ConfirmPendingAsync` | `ConfirmPending` | recuperação → cabeçalho → aceitação → `ConfirmAsync` → `[50]` | sim |
| `CancelPendingAsync` | `CancelPending` | recuperação → cabeçalho → aceitação → `CancelAsync` → `[50]` | sim |
| `ReverseAsync` | `Reverse` | ligação → conferência da original → contrato → `[10]` → `[20]` → executor (`Validate → regra → Execute → Confirm`) → `[50]` | sim; a original ganha a marca de estorno (§ Recuperação e estorno) |

- O modo viaja no TXC, em `BksExecutionMode`; `Complete` é o zero. O resultado não distingue
  "executou e aguarda" de "confirmou": quem distingue é a rota. [ADR-042]
- Os modos devolvem a **coleção de erros inteira**, por um núcleo único de execução; `Error` é o
  primeiro da coleção. [ADR-039]
- A avaliação responde o que a execução responderia até a regra: os mesmos códigos, na mesma ordem. A
  `spt` recebe só `Validate`, sem o bit `Register`, e o contexto não tem chave de idempotência. Devolve
  `BksResult<bool>`, sem expor o tipo do que a validação traz. O código de estorno recusa com `40013`.
  [ADR-039, ADR-064 item 5; FEAT-validacao-posprocessamento-avaliacao regras 33 a 38]
- O pendente exige `writes_log` no código; sem ele, recusa com `40011`, `OperationRequiresLog`, sem chamar
  a `spt`. O pendente não exige idempotência. [ADR-042, ADR-054 item 11; FEAT-pendente-decisao regras 4 e 5;
  FEAT-recuperacao-estorno regra 45]
- **Estado da entrega:** as seis rotas estão entregues. `ExecutePendingAsync` pela TASK-123;
  `ConfirmPendingAsync` e `CancelPendingAsync` pela TASK-125, com o núcleo `DecisionExecution`;
  `ReverseAsync` pela TASK-140. `EvaluateAsync` veio na TASK-152, pelo mesmo núcleo de execução, que para
  depois da regra. [TASKs 123, 125, 140 e 152, Resultado]
- O código de estorno só roda pelo `ReverseAsync`, e o `ReverseAsync` só roda código de estorno; fora
  disso, `40013`. [FEAT-recuperacao-estorno regra 29]
- A ordem do `ExecuteAsync` é: registro → sessão → autorização → catálogo → chave, com idempotência →
  contexto → fábrica → contrato → `[10]` → `[20]`, com idempotência → `[40]` → `[50]`. A `[10]` e a
  `[50]` entraram na 4d. [FEAT-transacao-executor; FEAT-validacao-posprocessamento-avaliacao regras 1 a 4]

**A pendente é achada por `BksTransactionKey(TransactionSeqLogId, TransactionCode)`**, no tenant da sessão —
não pela chave de idempotência: só há o que decidir depois de a execução gerar o NSU. A transação que não
existe, a de outro código e a de outro tenant recusam igual, com `60701`, sem dizer qual dos três casos foi.
A chave fica em **aguardando decisão**, com a saída gravada; o reenvio devolve a saída e o NSU sem
executar de novo, e "aguardando" não vence por tempo. [FEAT-pendente-decisao regras 6, 8, 11 e 13] A decisão segue § Quem decide, e a decisão
repetida, e reidrata o envelope pela fábrica do registro. [ADR-019, ADR-042]

O mesmo par identifica a
transação na recuperação e a original no estorno; o tipo se chamava `BksPendingKey` até a 4c-2.
[FEAT-recuperacao-estorno regra 45; ADR-062 item 4]

**O motor garante protocolo, não governança:** quem decide e quando, prazo de pendência, pendência
abandonada, alçada e consulta de pendentes em aberto ficam fora. [ADR-042]

### TXC e composição

- **O TXC viaja por parâmetro**, sem `AsyncLocal`, e as portas o recebem inteiro (ADR-020 NQ).
- **O nome público é `BksTransactionContext`**, imutável e sem retorno da `spt`; o NSU volta no
  resultado, em `TransactionSeqLogId`. O contexto tem o campo de mesmo nome, nulo na execução e preenchido
  na decisão com o NSU de quem decide. [ADR-053 itens 4 e 7; ADR-061]
- **A semente do envelope é `BksEnvelopeSeed(Context, Code)`, e o envelope expõe o contexto em
  `BksTransactionEnvelope<TOut>.Context`.** Os nomes nasceram na 4a e ficam; a FEAT passa a fixá-los, com
  o papel de cada membro. [ADR-058 item 1]
- **O `p_context` da `spt` leva o modo da regra e, no estorno, o NSU da original:** `{"bks":
  {"rule_in_spt": <valor da coluna>}}` em toda chamada, gravado no log, e `"reversal_of": <NSU>` ao lado
  do `bks` em toda chamada do estorno. [ADR-054 item 14, FEAT-transacao-executor; FEAT-recuperacao-estorno
  regra 32; TASK-140, Resultado]
- **`BksTransactionContext.ReversalOf`**, `long?`, traz o NSU da original no estorno e é nulo fora dele.
  O modo `Reverse` viaja em `BksExecutionMode`. [FEAT-recuperacao-estorno, tabela de entidades]
- **O TXC é somente leitura para o consumidor e não carrega retorno da `spt`**: o runner devolve o
  estado com o resultado (G07, G11 NQ). [ADR-041]
- **A composição não faz I/O:** o processo sobe com o banco fora do ar (ADR-016 NQ). Isso estende à
  composição a regra que já valia para a abertura de sessão.
- **Critério configuração × execução:** o que não muda entre requisições é configuração; o resto
  viaja no TXC.

[ADR-014]

---

## O papel da `spt`

`[AUTOR]` **A `spt` trabalha só a transação de banco: controle ACID na persistência.** É a diferença
central para o SPA de origem, onde a procedure implementava validação e regra de negócio.
[PAPEL-DA-SPT-E-ERROS.md §1]

A regra de negócio é implementada na camada de aplicação — e é para isso que existem os steps. O
motor não traz regra; ele dá o lugar onde a regra do consumidor roda com telemetria, idempotência e
log em volta.

O que se herda do SPA é a **mecânica**: bitmask de action, blocos `IF @pAction & @cXxx`, um único
`BEGIN TRAN`, `COMMIT` no fim, `ROLLBACK` em cada guarda. O que não se herda é a **decisão dentro da
procedure**.

> **Ausência de proibição, não volta do SPA.** Quem escreve a `spt` **pode** precisar manter alguma
> regra ali e reportá-la como erro de negócio — o motor aceita e repassa sem questionar. O que se
> abandonou é a `spt` como lugar natural da regra, não a liberdade de quem a implementa.
> [COLECAO-DE-ERROS.md §7, §10]

`[AUTOR]` **Regra na `spt` é prevista, não só tolerada.** A regra de negócio pode ficar em parte na
camada de stored procedures e conviver com validações e regras na aplicação. **Não há a restrição do
NQuantic**, onde a regra é proibida na procedure (Q-ACT-01 NQ). [ADR-014]

| Onde | Quando |
|---|---|
| aplicação — o `ApplyRuleAsync` do executor; a `[10]` só valida a entrada | o caso geral |
| `spt` | quando a guarda precisa do dado sob lock. O precedente é o ADR-045 NQ: o estorno repete a regra sob lock como guarda de integridade. Ou o código inteiro, com `rule_in_spt` no catálogo: o motor não chama o `ApplyRuleAsync`, e a `spt` aplica a regra nos pontos de regra do `Validate` e do `Execute` [ADR-054] |

O erro de negócio da `spt` volta pelo JSON de erro com tipo `Business`, e o motor repassa sem julgar.

### Estrutura dos blocos

`[AUTOR]` As `spt`, nas ações específicas, **abrem `BEGIN`**, fazem as alterações necessárias e
**commitam**, sempre com tratamento de erro que permita `ROLLBACK`. **Exceto validações**, que devem
ser blocos **apenas de consulta** — sem escrita, sem transação. [STEPS-E-ACTIONS.md §5]

A estrutura verificada em `docs/input/research/spa_lancccor.sql`, que é a base do template:
[`[PESQUISA]` em REGISTRO-IMPLICITO-NA-ACTION.md §4]

| O que acontece | Onde, no arquivo de referência |
|---|---|
| as cinco constantes de action com os valores `1 · 2 · 4 · 8 · 16` | linhas 90-100 |
| bloco `Validar` — **fora** da transação, com saída antecipada quando a action é só `Validate` | 167, 203 |
| `IF @@TRANCOUNT = 0 BEGIN TRANSACTION` — abre só se ninguém abriu antes | 218-223 |
| blocos `Registrar`, `Executar`, `Confirmar`, `Cancelar`, nessa ordem | 226, 331, 360, 430 |
| `COMMIT` único no fim, condicionado à flag | 459 |

Cada bloco termina com a mesma guarda: erro dispara `ROLLBACK` e retorno imediato.

A tabela acima é a referência SPA, em T-SQL. O template normativo é escrito em **PL/pgSQL**; a
estrutura de blocos se mantém. [ADR-015]

**A guarda de `@@TRANCOUNT` — fechada para PostgreSQL.** `[INFERIDO]` Uma `PROCEDURE` com `COMMIT`
ou `ROLLBACK` só roda chamada por `CALL` **fora** de bloco transacional aberto; dentro de um, o
próprio PostgreSQL recusa a chamada. O aninhamento que a guarda protegia não é possível nesse
dialeto, então o template PostgreSQL não tem guarda. [ADR-015]

**No dialeto SQL Server**, a guarda volta a ser decidida quando esse dialeto entrar. Não conta como
pergunta em aberto enquanto isso.

**Os blocos do template PostgreSQL**, na ordem: as constantes `1 · 2 · 4 · 8 · 16` e `c_persists`;
`Validate`, só consulta, com saída antecipada; a guarda do registro; o registro, etapa 1, com o bit
`16`; `Execute`, `Confirm` e `Cancel`, cada um no seu `IF`; o registro, etapa 2; o `COMMIT`. O template
é `app/sql/postgresql/templates/spt_template.sql`, que declara `spt_template` e não é aplicado na base.
[ADR-054, FEAT-esquema-sql regras 18 a 22]

**Os pontos de regra.** `[AUTOR]` O `Validate` e o `Execute` do template ganham um ponto de regra cada,
usado quando a regra é da `spt`. Os dois leem `p_context->'bks'->>'rule_in_spt'`; ausente ou nulo, vale
falso. A `spt` não lê o catálogo, e quem a chama fora do motor decide o modo pelo mesmo campo. No
`Validate`, a recusa é `p_status` e `p_error` com `type` `Business`, e `RETURN`; no `Execute`, a exceção
que desfaz o bloco. [ADR-054 item 14, FEAT-transacao-executor regra 82]

**Um bloco só com `EXCEPTION`, do registro ao registro.** A etapa 1 do registro, o negócio e a etapa 2
rodam dentro dele, e o `COMMIT` fica fora, porque o PostgreSQL não aceita `COMMIT` dentro de bloco com
`EXCEPTION`. Falha em qualquer ponto não deixa log nem mudança na chave. [ADR-052 item 5]

- **Recusa de negócio:** a `spt` preenche `p_status` e `p_error` e lança a exceção. O bloco desfaz o
  que foi escrito e devolve a recusa como veio. [ADR-052 item 8]
- **Falha inesperada:** a que chega ao `EXCEPTION` sem `p_status` preenchido volta como
  `Infrastructure` `50500`, com o `SQLSTATE` e sem a mensagem do banco, que pode carregar dado da
  transação. [ADR-052 item 8]
- **Action sem transição:** a `0` e o bit `16` sozinho não fazem nada e devolvem `p_status` 0. O
  registro só roda com o bit `16` e um bit de transição. [ADR-052 item 6]
- **Guarda da etapa 1 sem linha:** quando a etapa 1 devolve `p_rows = 0`, a `spt` termina sem erro e
  sem gravar; a chamada repetida devolve o desfecho. [TASK-053]
- **Erro da compensação:** o bloco `Cancel` passa o `p_payload->'error'`, quando presente, como `p_error`
  da etapa 2 do registro. [ADR-053 item 15, FEAT-transacao-executor regra 60]

A demonstração em `bks_sample` — a nota, a `spt` que grava, a de estorno e a de consulta — é a prova
executável do template e fica fora da instalação. [FEAT-esquema-sql regra 23]

### As `spx` e a `fcn` — uma por responsabilidade

`[AUTOR]` O princípio é a **responsabilidade única** [STEPS-E-ACTIONS.md §5]. A v3 o expressava como
"duas `spx`", uma para log e outra para idempotência. A v5 o aplica às rotinas que o QuanticCore
mostrou serem necessárias em volta dessas duas. [ADR-016]

| Rotina | Responsabilidade | Quem chama |
|---|---|---|
| `bks.spx_log_transaction` | escrita do log de negócio em cada action, em duas etapas — antes e depois do negócio —, e o envelope `info_*` **no mesmo `BEGIN TRAN`**; no `Confirm` e no `Cancel`, conclui a chave, salvo quando ela é nula [ADR-054 item 13] | a `spt` |
| `bks.spx_recover_transaction` | leitura do log e do estado da chave, por id ou pela chave, para apurar o estado e remontar `Confirm` ou `Cancel`; desde a 4c-2 acha a chave sem linha no log e devolve `p_key_user_id`, `p_key_device_id` e `p_key_age_seconds`, ao lado do `p_key_status` [FEAT-recuperacao-estorno regra 37; TASK-134] | o motor, na recuperação, no encerramento, na decisão e na conferência da original do estorno |
| `bks.spx_reverse_transaction` | marca de estorno na original no `Execute` do estorno, desfeita no `Cancel` dele, com as recusas `60600` a `60604` (§ Recuperação e estorno) | a `spt` de estorno |
| `bks.spx_idempotency` | estado corrente da chave e a linha da trilha; devolve `p_rows`, `0` quando o estado 1 é pedido numa chave que já existe [ADR-053 item 20]; grava quem abriu a chave, o passo sem transição e a conclusão condicional do encerramento (§ A chave de idempotência e a trilha) | a `spx` de log, por dentro, e o motor: a `[20]`, que grava o estado 1, o passo da compensação que falhou e o encerramento |
| `bks.fcn_idempotency` | consulta da chave | a etapa `[20]` |
| `bks.fcn_idempotency_attempt` | a trilha da chave, em ordem: os passos da recuperação | o motor, na recuperação [ADR-051] |

- **A de log continua encapsulando a de idempotência:** no caminho normal, a `spt` chama a de log.
- **A idempotência continua consultável por fora**, agora pela `fcn`.
- **Parâmetro fora do domínio é erro de programação:** a rotina lança `22023` com o nome dela e o do
  parâmetro. Recusa de regra, como a do estorno, nunca é exceção. [FEAT-esquema-sql regra 17]
- **Chamada que o motor nunca faria também é erro de programação:** gravar estado numa chave concluída,
  ou concluir chave ausente, lança `22023`. A exceção expõe o defeito no teste em vez de escondê-lo como
  desfecho de uma transação. [ADR-052 item 7]
- **A `spx_log_transaction` recebe a máscara inteira:** ignora `Validate` e `Register` e exige
  exatamente uma transição. Nenhuma `spt` limpa bits antes de chamar. [ADR-052 item 2]
- **O `source` do erro é o nome qualificado da rotina que recusou**, como `bks.spx_reverse_transaction`.
  [ADR-052 item 4]
- **Não existe equivalente ao `spxRegistrarInfoExecutar` do NQ.** Lá o motor grava o envelope depois
  do `Execute`; aqui ele entra na mesma transação da action, o que é mais atômico.

A `spx` de log é **transparente**: a `spt` não sabe se ela insere ou atualiza — para a transação
tanto faz. A `spt` só precisa saber **se foi feita**, a **chave** do que foi alterado e o
**retorno** que deve devolver.

Quando a guarda de uma etapa 1 não acha a linha, a `spx` de log devolve `p_rows = 0` e não muda nada:
quem decide o erro é a `spt`. [FEAT-esquema-sql regra 14]

---

## Acesso a dados

| Decisão | Fonte |
|---|---|
| Procedure-only; sem ORM, sem SQL ad-hoc | ADR-002 |
| O núcleo declara a porta de execução de procedure e não referencia driver | ADR-002 |
| Assinatura única para toda `spt`: **núcleo de parâmetros explícitos + `@pContext` + `@pPayload`**, e a saída. Substitui o "15 entrada + `@pPayload` + 4 saída" | ADR-002, ADR-004, **ajustado** por ADR-015 |
| **Parâmetros ligados por nome** no adapter, nunca por posição | ADR-015 |
| Saída por `INOUT` (PostgreSQL, primário); `OUTPUT` quando vier o SQL Server | ADR-002, ADR-015 |
| Payload como JSON único — sem parâmetros próprios por negócio; `jsonb`, sem teto | ADR-002, ADR-015 |
| Prefixos: `spt` (transação acionada pelo motor), `spx` (auxiliar), `fcn` (function). Sem `spi` nem `spc` | ADR-015 |
| Nomenclatura `snake_case`, sem aspas, com o prefixo: `spt_create_user`, `spx_log_transaction`, `fcn_idempotency`. Substitui o "sem underscore" da v3 | ADR-002, **ajustado** por ADR-015 |
| Objetos de banco em inglês — o schema é novo, não há legado a respeitar | ADR-002 |

### O layout da `spt`

`[AUTOR]` O layout de parâmetros fixos do NQuantic precisa ser adaptado. A passagem do contexto para
a `spt` fica **semelhante ao NQuantic**: cada campo do TXC vira **parâmetro explícito** da `spt`. A
diferença para o NQ é a ligação **por nome** no adapter, e não por posição — no NQ, trocar a ordem
de dois parâmetros manda valor para o campo errado sem erro (invariante A-07 NQ).
[ADR-015]

| Grupo | Parâmetros | Direção |
|---|---|---|
| identidade e origem | `TenantId`, `UserId`, `ApproverId?`, `Channel?`, `DeviceId` | entrada |
| transação | `TransactionCode`, `IdempotencyKey`, `Action` (bitmask), `ExpectedStatus`, `TargetStatus`, `ReferenceDate?` | entrada |
| identidade da transação | `TransactionId` — o NSU, gerado pela `spt` no `Execute`; no C# é `TransactionSeqLogId` | entrada e saída |
| rastreio | `CorrelationId`, `TraceId`, `SpanId` | entrada |
| domínio | `Context` (`jsonb`) — atributos do consumidor; é onde um banco poria agência e posto | entrada |
| mensagem | `Payload` (`jsonb`) | entrada |
| retorno | `PayloadOut` (`jsonb`), `Status`, `Error` (`jsonb`: tipo, código, mensagem, origem) | saída |

**Por que o `Context`:** sem ele, cada domínio pressiona para mudar a assinatura fixa. O motor
transporta o `Context` e não o abre, como já faz com o payload.

**O que sai do layout do NQuantic:** agência, posto, data contábil, NSU de grupo e instituição como
`SMALLINT` — são bancários.

**Grafia: `snake_case`, sem aspas** — `p_tenant_id`, `p_action`, `p_payload`. O PostgreSQL passa
para minúsculo o identificador sem aspas; com camelCase, a ligação por nome dependeria de aspas em
toda referência. [ADR-015]

Os tipos PostgreSQL exatos estão no template da `spt`: `text` para identidade, origem, códigos e
rastreio de texto; `smallint` para a action; `date` para a data de referência; `bigint` `INOUT` para o
`transaction_id`; `uuid` para o `correlation_id`; `jsonb` para contexto e payload; `jsonb` `INOUT` para
`p_payload_out` e `p_error`; `integer` `INOUT` para `p_status`. [FEAT-esquema-sql regra 19]
`TransactionId` substitui o NSU no nome do layout, e no C# ele é `TransactionSeqLogId`; e o ciclo do NSU (§ NSU) vale igual.

### Objetos auxiliares vindos do QuanticCore

`[AUTOR]` Os bancos core e cross do NQuantic são focados na autorização bancária, mas o **core tem
tabelas e rotinas do fluxo transacional** que o bks-motor espera — adotar o que for necessário.
[ADR-014, ADR-016]

| Objeto NQ | Papel | No bks |
|---|---|---|
| `LogTransacao` com `spxLogTransacao`, `spxRecuperarLogTransacao` e `spxEstornarLogTransacao` | log de negócio e fonte do desfecho | `bks.business_log` (§ Registro: log, chave e trilha) |
| `spxRegistrarInfoExecutar` | o motor grava `{input, output}` depois do `Execute` | envelope por action no log |
| `Idempotencia`, `ControleIdempotencia`, `spxPersistirIdempotencia`, `spxControleIdempotencia`, `fcnIdempotencia` | idempotência em três pernas, replay com o retorno original, trilha por tentativa | `bks.idempotency`, `bks.idempotency_attempt`, a `spx` e as duas `fcn` de idempotência [ADR-049, ADR-051] |
| catálogo `Transacao` | código, `spt`, contratos, versão, ativo, tempo limite | `bks.transaction_catalog`, lido por `SELECT` como no `NqTransactionCatalogAdapter`; com `writes_log`, `uses_idempotency` e `rule_in_spt`, como as do NQ 4.0.0, mas sem valor padrão [ADR-049, ADR-054] |
| `spt` 900/901/902 | anatomia da `spt` | só a anatomia, reescrita em PL/pgSQL |

**Fora:** funções de saldo e total, `spx` de lançamento, titularidade, bloqueio de carga, domínios,
preparação de dia contábil e a coluna `CorrelationId` das tabelas de lançamento.

`ConfiguracaoSnapshot` do QuanticCore não entra: nenhum papel dela foi identificado fora do bancário. `[INFERIDO]`

**O entregável inclui os scripts SQL, não só a biblioteca.** Sem eles o pacote compila e falha em
execução. Os scripts cobrem as tabelas do log, da chave, da trilha e do catálogo, as `spx` e `fcn`
auxiliares e o template de `spt` normativo. [ADR-049] Há um conjunto **por dialeto**, e o template de `spt` também varia com
o dialeto. [ADR-002, ENTREGAVEL-SCRIPTS-SQL.md]

Os scripts chegam ao consumidor num artefato separado da mesma release, e migram por `migrations/` só
acrescentadas, registradas em `bks.schema_version` e aplicadas pelo consumidor. [ADR-045]

---

## Ciclo de vida da transação

```
Pending -> Executing -> Executed -> Confirmed -> Reversed
   |           |            |
   +-----------+------------+--> Cancelled
               |
               +--> ExecutionUnknown (sem linha no log, além do timeout_seconds do código)

qualquer compensação que falhe -> CompensationFailed
```

**As actions permitidas derivam só do estado**, sem olhar o tempo nem o registro do consumidor. A
recuperação as devolve em `BksAllowedAction`. [FEAT-recuperacao-estorno regras 14 a 17]

| `BksStatus` | Actions permitidas | O que o cliente faz |
|---|---|---|
| `Pending` | — | não sai da recuperação: antes do `Execute` e durante a `spt`, a chave é a mesma, e o estado devolvido é `Executing` |
| `Executing` | nenhuma | espera; a chave está em andamento dentro do tempo limite |
| `ExecutionUnknown` | `Close` | `CloseUnknownAsync`, com o mesmo usuário, dispositivo e canal |
| `Executed` | `Confirm`, `Cancel` | `ConfirmPendingAsync` ou `CancelPendingAsync`, venha a transação do modo pendente ou de uma execução completa que caiu antes do `Confirm` |
| `Confirmed` | `Reverse` | `ReverseAsync` com um código de estorno ligado; sem ele, a action aparece e o estorno recusa com `40013`. O motor também leva a `Reversed`, sem referência, quando a `[50]` crítica falha [ADR-030] |
| `Cancelled` / `Reversed` | nenhuma | terminal; a decisão repetida devolve o desfecho (§ Quem decide, e a decisão repetida) |
| `CompensationFailed` | nenhuma | intervenção humana |

A transição é validada de forma **atômica no `UPDATE`** com guarda de status, nunca num `IF`
anterior — o que resolve concorrência sem lock explícito: em dois `Confirm` simultâneos só um
encontra o estado esperado. `p_expected_status` permite forçar a guarda em retomada e estorno; desde a
4d, a etapa 1 do `Cancel` o lê para escolher entre a linha `P` e a `C` (§ Recuperação e estorno). [ADR-063]
[ADR-003]

`Executing` não trava para sempre: passado o `timeout_seconds` do código, sem linha no log, o estado
apurado vira `ExecutionUnknown` — o motor não sabe se o `Execute` commitou e diz que não sabe. Com o
tempo limite zero, nunca vira. [ADR-003; FEAT-recuperacao-estorno regra 12]

### Quem decide, e a decisão repetida

**O cabeçalho da decisão é o da execução.** `[AUTOR]` `Confirm` e `Cancel` de uma transação já
executada trazem o mesmo cabeçalho do `Execute` — `UserId`, `DeviceId`, `Channel` e chave de
idempotência —, mais o NSU da transação a decidir. O `ApproverId` só é conferido quando a
execução gravou um. (ADR-050 NQ, adotado como no NQuantic)

- A divergência recusa com `60700`, `DecisionHeaderMismatch`, nomeando o primeiro campo diferente, na
  ordem usuário, dispositivo, canal e chave, sem mostrar os valores. [FEAT-pendente-decisao regra 14]
- A conferência vem **antes** da tabela abaixo: nem a transação já decidida devolve o desfecho a outro
  cabeçalho.

O NQuantic chegou a essa regra por um defeito: com outra chave na decisão, a chave da execução nunca
era concluída e ficava "aguardando" para sempre.

**A varredura de órfã não ganha exceção.** `[AUTOR]` A varredura do host (ADR-003) abre a sessão
com o cabeçalho gravado, que a recuperação devolve, e aciona o `Cancel` passando o NSU.
Consequência: o log registra como autor da decisão o cabeçalho original, e não a identidade de quem
disparou a varredura. A órfã sem linha no log não tem o que decidir: o host a encerra com
`CloseUnknownAsync`, também com o cabeçalho gravado na chave. [FEAT-recuperacao-estorno regras 16 a 20]

**A decisão repetida é replay.** `[AUTOR]` Pedir de novo uma decisão já tomada devolve o desfecho da
primeira vez, **sem chamar a `spt`**. Diferente do NQuantic, o bks distingue `Cancelled` de
`Reversed`, e a resposta distingue também. (ADR-053 NQ)

| Pedido | Estado | Resposta |
|---|---|---|
| `Cancel` | `Cancelled` | a saída do primeiro cancelamento e, sem ela, a do `Execute`; sem nenhuma, sucesso nulo se o cancelamento foi pedido pelo consumidor, e `60999` se veio de outro motivo, como a compensação |
| `Confirm` | `Confirmed` | a saída do `Confirm` e, sem ela, a do `Execute` |
| `Confirm` | `Cancelled` | `60702`, `ConfirmOfCancelledTransaction` |
| `Cancel` | `Confirmed` | `60701`: não está pendente, e desfazer a confirmada é estorno |
| `Confirm` | `Reversed` | `60701` |
| `Cancel` | `Reversed` | `60703`, `CancelOfReversedTransaction`, com o `reversal_transaction_id` na mensagem |

O reenvio não chama a `spt` e não grava log, chave nem trilha. [FEAT-pendente-decisao regras 16 e 17,
tabela de aceitação]

`Cancelled` e `Reversed` continuam terminais: a decisão repetida responde, mas não muda o estado.

[ADR-019]

**A recusa sem pendente cita a transação.** `[AUTOR]` Quando `Confirm` ou `Cancel` não acha a
transação a decidir, a mensagem nomeia o `transaction_id` pedido ("não há transação {transaction_id}
pendente a decidir"). Muda só o texto; código e tipo não mudam. [ADR-023]

---

## Registro: log, chave e trilha

`[AUTOR]` **Sem journal separado.** O estado durável fica em três tabelas do schema `bks`, como no motor
NQuantic 3.x, que não tem journal: o estado vive na `LogTransacao`, na `Idempotencia` e na
`ControleIdempotencia`. [ADR-049]

| Tabela | O que guarda | Quem escreve |
|---|---|---|
| `bks.business_log` | o fato de negócio: id da transação, cabeçalho, status, marca de estorno, envelope por action, `context` | a `spx` de log, de dentro da `spt` |
| `bks.idempotency` | o estado corrente da chave e os dados brutos do desfecho | a `spx` de idempotência, chamada pela de log e pelo motor |
| `bks.idempotency_attempt` | a trilha da chave: uma linha por chamada que mudou o estado | a `spx` de idempotência |

Até a v16, um journal de três tabelas — `bks_transaction`, `bks_transaction_step` e `bks_idempotency` —
ficava ao lado do log. O ADR-049 o tirou: duplicava o que o log e a chave já guardam. O payload do
`Execute` bem-sucedido é o `info_execute` do log; o vínculo do estorno com a original é a coluna
`reversal_of` do log. [ADR-049]

**A auditoria entra no mesmo `BEGIN TRAN` do negócio.** Não há transação autônoma: se a `spt` sai
por `ROLLBACK`, a auditoria vai junto, e isso está correto — nada commitou, o banco está como
estava, e o `Execute` devolveu erro. [ADR-005, supersede ADR-003]

### O log de negócio — dois campos

`[AUTOR]` **Dois campos, e é o segundo que carrega o significado.** [STEPS-E-ACTIONS.md §4]

| Campo | Domínio | O que diz |
|---|---|---|
| status | `P` · `C` — **só esses dois** | a transação está pendente ou foi confirmada |
| estorno | `null` por padrão, ou marcado | houve estorno |

| status | estorno | Leitura |
|---|---|---|
| `P` | `null` | em curso, nada aconteceu ainda |
| `P` | marcado | **a pendente foi estornada** — cancelamento automático, ainda no fluxo |
| `C` | `null` | concluída |
| `C` | marcado | **depois de confirmada, outra transação veio e a estornou** |

**O `E` como terceiro valor de status não existe.** Estorno é o segundo campo, não um valor do
primeiro. Um status único com três valores perderia justamente a distinção entre cancelar o que
estava pendente e estornar o que já estava confirmado.

A `spx_log_transaction` escreve em duas etapas por action: a 1 antes do negócio, a 2 depois.
[ADR-049, FEAT-esquema-sql regra 14]

| Action | Etapa 1 | Etapa 2 |
|---|---|---|
| `Execute` | com chave, lê a chave com `FOR SHARE` e, se ela existe e não está em andamento, devolve `p_rows = 0` sem inserir; senão gera `transaction_id` da sequência e insere a linha `P` com o `input`, o `reversal_of`, o usuário e o dispositivo [FEAT-recuperacao-estorno regra 24; TASK-134] | grava o `output` em `info_execute` |
| `Confirm` | passa de `P` a `C`, com guarda no `UPDATE`, e grava o `input` | grava o `output`, preenche `completed_at` e conclui a chave com 2, com `coalesce(p_output, info_execute->'output')` no `raw_data` [ADR-052 item 1, ADR-053 item 12] |
| `Cancel` | marca `reversed_at`, com guarda de linha em `P` e não marcada, sem tocar no status, e grava o `input`; a linha confirmada não é marcada [FEAT-pendente-decisao regra 31; TASK-125] | grava o `output`, preenche `completed_at` e conclui a chave com 3 e o erro |

No `Cancel` sem erro informado, o erro gravado na chave é `Business` `60999`, "A transação não foi
executada". `Validate` sozinho não chama a rotina, e a chamada sem o bit `Register` também não. Com a
chave nula, a rotina não conclui chave. [FEAT-esquema-sql regra 14, ADR-054]

### Estados do motor × log e chave

`[AUTOR]` A correspondência fechada no ADR-016 continua, agora sem journal. [ADR-016, ADR-049]

1. **O log guarda o fato de negócio.** `Pending`, `Executing`, `ExecutionUnknown` e
   `CompensationFailed` são estados operacionais: não aparecem no log e **não viram coluna**; o motor
   os apura pela chave, pela trilha e pelo log. [ADR-049]
2. **`Cancelled` e `Reversed` continuam como nomes no motor.** São a projeção do par do log para quem
   consome a API; o par fica só no log.
3. **O par (`P`/`C`, estorno) do ADR-010 fica.** O `Waiting` do NQuantic não entra no log. A espera
   pela decisão do modo pendente é estado da **chave de idempotência**, "aguardando decisão", não um
   terceiro valor do log: no log, a pendente é (`P`, null) como qualquer executada. [ADR-039, ADR-042]
4. **O log é a fonte de verdade do desfecho de negócio.** Ele é escrito no mesmo `BEGIN TRAN` da
   `spt` (ADR-005): commita ou some junto com o negócio. É a lição do ADR-028 NQ.
5. **`ExecutionUnknown` se resolve lendo o log.** Se existe a linha (`P`, null), o `Execute`
   commitou e o estado apurado é `Executed`. Se não existe, nada commitou e a transação pode ir a
   `Cancelled` sem compensação. O motor **apura**; quem decide o passo seguinte continua sendo o
   consumidor.

| Estado do motor | Log (status, estorno) | Observação |
|---|---|---|
| `Pending` | sem linha | a chave está em 1; a recuperação não o distingue de `Executing` e devolve `Executing` [FEAT-recuperacao-estorno regra 14] |
| `Executing` | sem linha commitada | a chave está em 1 dentro do `timeout_seconds` do código, ou com ele zero |
| `Executed` | (`P`, null) | o último passo da trilha não é um `Cancel` que falhou |
| `ExecutionUnknown` | sem linha | a chave está em 1 além do `timeout_seconds`; com a linha, a transação é `Executed` [FEAT-recuperacao-estorno regra 12] |
| `Confirmed` | (`C`, null) | |
| `Cancelled` | (`P`, marcado) **ou** sem linha com a chave em 3 | com linha, cancelamento da própria transação, sem transação de estorno; sem linha, a falha antes do commit do `Execute` ou o encerramento |
| `Reversed` | (`C`, marcado) | com a referência à transação de estorno; sem referência quando o motor estornou por falha da `[50]` crítica [ADR-030] |
| `CompensationFailed` | (`P`, null) ou (`C`, null) | o último passo da trilha é o `Cancel` com `50204`, gravado pelo motor; com `C`, é o estorno automático que falhou. Na linha sem chave não é apurável e sai `Executed`; intervenção humana [ADR-049; FEAT-recuperacao-estorno regras 11, 13 e 46; TASK-156, Resultado] |
| modo Evaluate | sem linha | não persiste |

**A marca de estorno vira duas colunas:** `reversed_at` (`timestamptz`, nula por padrão; preenchida,
é a marca) e `reversal_transaction_id` (nulo em `Cancelled` e no estorno automático, preenchido em
`Reversed` por transação). Ajusta a forma do campo "estorno" do ADR-010, sem mudar o significado.

### Colunas do log de negócio

Adaptadas da `LogTransacao` do QuanticCore. [ADR-016, ADR-049, FEAT-esquema-sql regra 9]

| Coluna | Origem no NQ | Observação |
|---|---|---|
| `tenant_id` | `InstituicaoId` | parte da chave |
| `transaction_id` | `Nsu` | parte da chave; da sequência `bks.transaction_id_seq`, gerado dentro da `spt` |
| `channel` | `Canal` | padrão `''` |
| `idempotency_key` | `ChaveIdempotencia` | nula no código com log e sem idempotência [ADR-054 item 13] |
| `user_id`, `device_id`, `approver_id` | `Operador`, `Terminal`, `Supervisor` | **o cabeçalho da execução**, com `channel` e `idempotency_key`; a decisão o confere (§ Quem decide, e a decisão repetida). `approver_id` é nulo quando não houve aprovador |
| `transaction_code` | `CodigoTransacao` | |
| `status` | `Status` | `P` · `C` |
| `reversed_at`, `reversal_transaction_id` | `SituacaoEstorno`, `NsuEstorno` | a marca de estorno |
| `reversal_of` | — | na linha de estorno, a transação original; nulo fora do estorno [ADR-049] |
| `reference_date` | `DataContabil` | **opcional e fora da chave** — vem da porta de data de referência (ADR-001) |
| `info_execute`, `info_confirm`, `info_cancel` | `Info*` | envelope `{input, output}` por action, em `jsonb`; é daqui que a recuperação remonta `Confirm` e `Cancel`. `Validate` não grava, e não há `info_validate` |
| `details` | `Detalhes` | |
| `context` | colunas de domínio do NQ (produto, conta, valor) | `jsonb` com atributos do consumidor; o motor não abre |
| `created_at`, `completed_at` | `DataCriacao`, `DataConclusao` | `completed_at` nulo até concluir |

**Chave e índices:** chave primária `(tenant_id, transaction_id)`. Índice único `(tenant_id, channel,
idempotency_key)`: uma chave, uma transação. O PostgreSQL trata chaves nulas como distintas, e as linhas
sem chave convivem [ADR-054 item 13]. Índice único parcial `(tenant_id, reversal_of)` onde
`reversal_of` não é nulo e `reversed_at` é nulo: **um estorno ativo por original**. Índice
`(tenant_id, created_at)` onde `status = 'P'` e `reversed_at` é nulo, para a varredura de pendentes.
**Saem** agência, lote, sincronização com o legado e os campos de conta e valor. [ADR-049]

**O motor entrega a tabela.** `[AUTOR]` A tabela é `bks.business_log`, de posse do motor e criada pelo
script dele. O consumidor **não altera colunas**; pode criar índices, inclusive por expressão sobre o
`context`. [ADR-016, ADR-049]

No NQuantic a posse é a mesma: o consumidor nunca toca na `LogTransacao`. Ela é escrita pela `spx`
interna à `spt` e lida pelo motor. As diferenças no bks:
- o motor **cria** a tabela, porque não há legado;
- as colunas bancárias fixas do NQ (produto, conta, valor) dão lugar a um **`context jsonb`**, porque
  o domínio é genérico.

Exemplo: um sistema de pedidos que quer buscar por `order_id` grava o id no `context` e cria
`CREATE INDEX ... ON bks.business_log ((context->>'order_id'))`.

### A chave de idempotência e a trilha

`[AUTOR]` **O estado da chave é `smallint` de 1 a 4, como no NQ.** [ADR-049, FEAT-esquema-sql regras
10 a 13]

| `status` da chave | Significado | Desfecho na consulta (`fcn_idempotency`) |
|---|---|---|
| — (chave ausente) | — | `0`, segue |
| `1` | pendente | `3`, em andamento; o reenvio recusa com `40010` |
| `2` | concluída | `1`, sucesso |
| `3` | erro | `2`, erro; o reenvio devolve o erro gravado, inclusive o `60708` do encerramento |
| `4` | aguardando decisão | `4`, aguardando; o reenvio devolve a saída gravada do `Execute` e o NSU [FEAT-pendente-decisao regra 8] |

- **`bks.idempotency`**: chave primária `(tenant_id, channel, idempotency_key)`, `channel` padrão `''`;
  `transaction_code`, `status`, `transaction_id` (nulo até o `Execute`), `raw_data` (os dados brutos do
  sucesso, nunca a resposta pronta), `error`, `created_at` e `completed_at`. Desde a 4c-2 tem também
  `user_id` e `device_id`, `text`, de quem abriu a chave. [FEAT-recuperacao-estorno regra 38; TASK-134]
- **`bks.idempotency_attempt`**: a trilha, uma linha por chamada que mudou o estado, com `sequence`
  1, 2, 3… por chave, `action`, `status`, `transaction_id`, `code`, `message` e `created_at`. É também
  a fonte dos passos da recuperação [ADR-051].
- **`fcn_idempotency`**: devolve sempre uma linha, com o desfecho, o código da transação que registrou a
  chave, o `transaction_id`, o `raw_data` e o `error`. O script a remove e a cria de novo, porque mudou o
  que ela devolve. [FEAT-idempotencia-replay-cache regras 14 e 39; TASK-109, Status]
- **`spx_idempotency`**: chave ausente insere com 1 ou 4; chave em 1 ou 4 atualiza para o estado
  recebido; 2 grava `raw_data`, 3 grava `error`, e os dois preenchem `completed_at`; chave já
  concluída, ou 2 e 3 numa chave ausente, lança `22023`. Roda na transação de quem chama. Devolve
  `p_rows`: pedir o estado 1 numa chave que já existe não muda nada, não grava trilha e devolve `0`; os
  demais caminhos devolvem `1` [ADR-052 item 7, ADR-053 item 20]. Desde a 4c-2 recebe `p_user_id` e
  `p_device_id`, gravados só quando a chave nasce. Com `p_attempt_only`, só acrescenta à trilha o passo
  da action com o estado atual da chave, sem mudá-la. Com `p_close_unlogged`, só conclui em 3 a chave em
  1 sem linha no log, sob o lock da chave, e senão devolve `0`. [TASK-134, TASK-136 e TASK-138, Resultado;
  commit `5515fb5`]

**Concluir é concluir, confirmando ou cancelando.** `[AUTOR]` O `Confirm` conclui a chave com 2. O
`Cancel`, quando cancela de fato, grava o erro — o que a compensação levou no campo `error` do `p_payload`, ou o padrão "a transação
não foi executada" — e conclui a chave com 3, na mesma transação SQL da `spt`. (ADR-052 NQ, só a parte
genérica) [ADR-019, ADR-049]

**Falha antes do commit do `Execute` não chega à `spx` de log:** o motor conclui a chave com 3 e o erro,
para que a chave gravada em 1 não fique pendente para sempre. **Tempo limite no `Execute` ou no
`Confirm` deixa a chave em 1, sem compensar:** o desfecho é desconhecido. A recuperação o apura: com
linha no log, `Executed`; sem ela, além do tempo limite, `ExecutionUnknown`, que o encerramento fecha.
[ADR-053 itens 18, 19 e 21; FEAT-recuperacao-estorno regras 11, 12 e 21]

**`TenantId` e `Channel` compõem a chave.** Dois tenants podem usar a mesma chave sem colidir, e a
chave tem **retenção** no lugar da purga por virada de dia contábil do NQuantic. [ADR-016]

**Retenção: fora do motor.** `[AUTOR]` A limpeza da chave e da trilha é feita por um **serviço à
parte, ainda a projetar, conforme o contexto do negócio**. O motor não purga e não entrega procedure
de purga. [ADR-016]

O README de `app/sql/` registra a única regra que esse serviço precisa respeitar: **não apagar a chave
de uma transação que não chegou a estado terminal** — com o estado na chave, não apagar chave em 1 ou
em 4. Apagar essa chave permitiria executar a mesma transação duas vezes. O log de negócio é histórico
permanente. [ADR-016, FEAT-esquema-sql CA-23]

**A chave e a trilha não têm chave estrangeira**, e a segunda regra do serviço de retenção vem daí:
**quem limpa remove a chave e a trilha dela na mesma transação de banco**, nunca uma sem a outra. Uma chave
apagada sem a trilha, reusada depois, continuaria a sequência antiga, e a recuperação leria as duas trilhas
misturadas. A chave estrangeira cobraria uma busca no índice da chave a cada escrita na trilha, em toda
transação com idempotência. O porquê vai ao `ARCHITECTURE.md` e ao README de `app/sql/`. [ADR-060]

**Ordem interna do template e geração do NSU:** [fechado em 2026-09-08]

- o bloco de registro roda **antes** do `Execute` dentro da `spt`
- o NSU é gerado **dentro** da transação, na `spx` de log, e **só quando a action é `Execute`** —
  `Confirm` e `Cancel` não geram, apenas atualizam o registro daquele NSU
- cada action é testada por bitmask em bloco independente, de modo que a ausência de um bloco não
  produz erro

---

## Dados: o que o motor abre e o que não abre

| | Formato | Quem conhece |
|---|---|---|
| `@pPayload` (entrada) | **negociado** entre aplicação e `spt` | aplicação e procedure — o motor não abre |
| `data` dentro de `@pResult` | **negociado** | aplicação e procedure — o motor não abre |
| `success`, `nsu`, `error` | **padrão do motor** | o motor lê e roteia |

Envelope de saída: [ADR-004]

```json
{ "success": true,  "nsu": 1048576, "data": { "..." } }
{ "success": false, "error": { "type": "business", "code": 60012, "message": "...", "source": "spt_create_user" } }
```

**O envelope permanece com `error` singular.** A `spt` não acumula: reporta no primeiro erro e sai.
O acúmulo é da camada de aplicação, onde há encadeamento — dentro da procedure o primeiro erro
dispara `ROLLBACK` e encerra, e seguir acumulando depois do rollback não produziria informação útil.
[COLECAO-DE-ERROS.md §3]

"Modelos integrados aos dados" — a expressão que abriu o projeto — significa **ausência de camada de
de-para**: sem mapeador, sem DTO de infraestrutura, sem entidade intermediária. [ADR-004]

**Herança de resultado entre actions.** O envelope tem um `data` único. Uma action que retorna
sucesso com `data` vazio herda o `data` do `Execute` da transação corrente. A fonte é o contexto em
memória da requisição — nem a chave nem a trilha são consultadas para isso.
[ADR-006]

### Replay

`bks.idempotency` guarda **dados brutos** e o estado da chave, não a resposta pronta — só a
aplicação conhece o contrato do serviço que expõe. Encontrar a chave **não é erro**: a etapa `[20]`
devolve o resultado da primeira execução, intacto, e encerra. **O resultado não leva marca de
replay**: `BksResult<T>` não tem `IsReplay`, e o replay aparece na telemetria da idempotência. Não há
handler de replay: o adapter recebe o mesmo resultado de uma execução normal. [ADR-004, ADR-048]

**Reenviar a chave de uma transação cancelada devolve o erro gravado no cancelamento**, e não o
NSU pendente. No cancelamento pedido, o erro é o `60705`. [ADR-019; FEAT-pendente-decisao regra 27]

**O reenvio é a 4b, entregue em 2026-12-03.** O sucesso reenviado vem dos dados brutos da chave,
desserializados no `TOut`, com o NSU da chave, sem nova conferência contra o `output_schema`;
dados brutos fora do `TOut` recusam com `50106`. O erro reenviado é o `BksError` gravado, com a origem, e
o par reportável segue a mesma regra da primeira chamada. A chave em andamento recusa com `40010`; a chave
aguardando decisão, desde a 4c-1, devolve a saída gravada do `Execute` e o NSU [FEAT-pendente-decisao
regra 8; TASK-123, Status], e o `40008` fica para a corrida e para a chave de outro código. O reenvio não chama o
executor nem a `spt` e não grava log, chave nem trilha. [FEAT-idempotencia-replay-cache regras 6 a 12 e
39]

A decisão repetida (§ Quem decide, e a decisão repetida) **não consulta a idempotência**: a fonte
dela é o log. (ADR-053 NQ)

### NSU

`@pNsu` vai `0` na entrada do `Execute` e volta preenchido pela `spx` de log; em `Confirm` e `Cancel`
vai o valor obtido e ecoa igual. Só o motor o escreve, e só no retorno do `Execute`. Vive no log e no
resultado, **não na sessão**. [ADR-004, ADR-049]

`[AUTOR]` **Na API, o NSU se chama `TransactionSeqLogId`**, em `BksResult<T>`, `BksTransactionKey`,
`BksIdempotencyEntry`, `BksTransactionState` e `BksTransactionContext`. No contexto ele vem nulo na execução, porque o número
ainda não existe quando a fábrica do envelope roda, e na decisão traz o NSU que quem decide passou. O
contexto continua imutável e nunca recebe o retorno da `spt`. No estorno, o contexto traz também o NSU
da original, em `ReversalOf`. A chave de idempotência, do cliente, e o código da transação, o tipo, são
outros dois identificadores. [ADR-061; FEAT-recuperacao-estorno regra 32]

`[AUTOR]` **NSU não é vocabulário bancário** — é regra de **identidade de transação**. Sequencial
gerado dentro da transação é o que garante ordem e unicidade em qualquer domínio. O mesmo vale para
o status do log (auditoria, não estado de conta) e para a data de referência: **todo sistema tem sua
contabilidade** e trabalha só com datas válidas. [PAPEL-DA-SPT-E-ERROS.md §2]

---

## Erros

### O princípio

`[AUTOR]` **O motor não tem como prever como o negócio quer reportar seus erros. Ele apenas orienta
e trata o que lhe cabe no próprio funcionamento.** [COLECAO-DE-ERROS.md §7]

Três consequências, e elas governam tudo nesta seção:

- **Quem decide se um erro é de negócio ou de infraestrutura é o cliente do motor**, porque a regra
  está na aplicação. O motor classifica só o que ele mesmo produz.
- **Quem o motor chama tem autonomia de report.** A `spt` classifica; o motor **aceita e repassa,
  sem questionar** — e registra que a origem foi o banco.
- **A política de exposição é do cliente, inteira.**

Exemplo do autor, que mostra a fronteira: um dado consultado **de uma transação de negócio** que não
existe é erro de negócio; um **dado auxiliar** consultado sem o qual a transação não pode seguir é
erro de infraestrutura, tratado e registrado. Quem faz essa distinção é a aplicação.

### Os dois eixos

`[AUTOR]` Herdados do SPA2, onde cada erro carregava um eixo externo (visão do cliente) e um interno
(diagnóstico técnico). O que **não** se herda é o `RAISERROR` com `RETURN 1`: era mecânica de VB6, e
severidade 11 converteria em exceção justamente o erro que o Result Pattern existe para não
converter. [COLECAO-DE-ERROS.md §1, §2]

| Eixo | Campo | Valores |
|---|---|---|
| externo — natureza do erro | `Type` | `Contract` · `Infrastructure` · `Business` · `Security` |
| interno — de onde veio | `Origin` | `Engine` · `SqlRuntime` · `SqlTransaction` · `SqlBusiness` · `Network` · `Application` |

`Application` é a origem do erro que o código do consumidor produz, como a recusa do `ApplyRuleAsync`.
`Engine` fica para o que o próprio motor recusa. O valor entrou na emenda da 4a. [ADR-055 item 2; TASK-094, Status]

O erro do motor carrega, além dos dois eixos, código, mensagem e fonte. **Não há campo de
exposição** — a política é do cliente. [COLECAO-DE-ERROS.md §9]

**O resultado carrega coleção de erros, não um só**, porque quem produz mais de um é o pipeline, não
o banco. O primeiro da lista continua acessível para quem só quer um. [COLECAO-DE-ERROS.md §3]

### Faixas de código

| Faixa | Tipo | Quem gera |
|---|---|---|
| 40000-49999 | `Contract` | motor, antes de tocar o banco |
| 50000-59999 | `Infrastructure` | motor e as `spx` |
| 60000-69999 | `Business` | a `spt`; e o motor, nas recusas de decisão, de recuperação e de encerramento e na conferência da original do estorno |
| 70000-79999 | `Security` | motor — identidade e autorização |

**Códigos já fixados pelo esquema** [ADR-049, ADR-050, ADR-052, FEAT-esquema-sql]:

| Código | `Type` | Quem gera | O quê |
|---|---|---|---|
| `50500` | `Infrastructure` | a `spt` | falha inesperada, que chegou ao `EXCEPTION` sem `p_status` preenchido; leva o `SQLSTATE` [ADR-052 item 8] |
| `50600` | `Infrastructure` | a `spt` que persiste | a chamada transicionadora chegou sem o bit `Register` |
| `60100` | `Business` | a `spt` de demonstração | texto vazio no `Validate` |
| `60600` a `60604` | `Business` | `spx_reverse_transaction`; os quatro primeiros também o motor, com origem `Engine`, desde a 4c-2 | as recusas de estorno (§ Recuperação e estorno) |
| `60708` | `Business` | o template da `spt` | a etapa 1 do `Execute` não inseriu, porque a chave já foi concluída; é também a causa do encerramento [FEAT-recuperacao-estorno regra 24] |
| `60999` | `Business` | `spx_log_transaction` | o erro padrão do `Cancel` sem erro informado, "A transação não foi executada" |

**Códigos da 4a**, aprovados pelo autor em 2026-11-17 [FEAT-transacao-executor regra 63, ADR-053 itens 11
e 16]:

| Código | `Type` | O quê |
|---|---|---|
| `40002` | `Contract` | código sem registro na composição |
| `40003` | `Contract` | `TIn` ou `TOut` diferentes do registro |
| `40004` | `Contract` | o tipo do corpo da mensagem não bate com o `input_schema` |
| `40005` | `Contract` | o payload viola o `input_schema`, um erro por violação |
| `40006` | `Contract` | duas transicionadoras na mesma máscara |
| `40007` | `Contract` | chave nula ou vazia no código com `uses_idempotency`, conferida depois do catálogo |
| `40008` | `Contract` | a corrida na mesma chave e, desde a 4b, a chave registrada por outro código de transação |
| `40009` | `Contract` | uso concorrente da mesma sessão |
| `50002` | `Infrastructure` | falha inesperada na execução |
| `50101` | `Infrastructure` | código sem linha ativa no catálogo |
| `50102` | `Infrastructure` | schema ilegível ou `spt_name` fora do formato |
| `50103` | `Infrastructure` | a `spt` do catálogo não existe no banco |
| `50104` | `Infrastructure` | tempo limite da `spt` esgotado |
| `50105` | `Infrastructure` | falha do banco sem envelope |
| `50106` | `Infrastructure` | retorno da `spt` fora do contrato |
| `50107` | `Infrastructure` | saída da `spt` fora do `output_schema` |
| `50201` | `Infrastructure` | ação transicionadora devolve sucesso sem chamar a `spt` |
| `50202` | `Infrastructure` | segunda chamada à `spt` na mesma ação |
| `50203` | `Infrastructure` | chamada cancelada entre o `Execute` e o `Confirm`, causa do `Cancel` [ADR-057] |
| `50204` | `Infrastructure` | a compensação falhou |
| `70002` | `Security` | autorização negada, qualquer que seja o motivo |

**Códigos da 4b** [FEAT-idempotencia-replay-cache regra 30]:

| Código | `Type` | Constante | O quê |
|---|---|---|---|
| `40010` | `Contract` | `ExecutionInProgress` | a chave em andamento; desde a 4c-1, não mais a aguardando decisão |
| `50301` | `Infrastructure` | `CriticalIdempotencyCacheFailed` | o cache declarado crítico falhou ou lançou |

**Códigos da 4c-1** [FEAT-pendente-decisao, tabela de erros; TASK-119, Status]:

| Código | `Type` | Constante | O quê |
|---|---|---|---|
| `40011` | `Contract` | `OperationRequiresLog` | modo pendente ou decisão em código sem `writes_log`; a constante se chamava `PendingModeRequiresLog` até a 4c-2 |
| `60700` | `Business` | `DecisionHeaderMismatch` | cabeçalho da decisão diferente do da execução |
| `60701` | `Business` | `NoPendingTransaction` | não há pendente a decidir com esse NSU e código, inclusive na decisão concorrente |
| `60702` | `Business` | `ConfirmOfCancelledTransaction` | confirmar a cancelada |
| `60703` | `Business` | `CancelOfReversedTransaction` | cancelar a estornada |
| `60704` | `Business` | `RehydrationReturnedNull` | `rehydrate` devolveu nulo |
| `60705` | `Business` | `CancelledByDecision` | causa do cancelamento pedido |

**Códigos da 4c-2** [FEAT-recuperacao-estorno, tabela de erros e regra 39; TASK-132, Status]:

| Código | `Type` | Constante | O quê |
|---|---|---|---|
| `40011` | `Contract` | `OperationRequiresLog` | ampliado: também a recuperação, o encerramento e o estorno em código sem `writes_log` |
| `40012` | `Contract` | `ReversalOfOtherCode` | a original informada é de código diferente do ligado ao estorno |
| `40013` | `Contract` | `ReversalRouteMismatch` | código de estorno fora do `ReverseAsync`, ou `ReverseAsync` com código que não é de estorno |
| `60706` | `Business` | `TransactionNotFound` | a recuperação não acha a transação com esse identificador e código |
| `60707` | `Business` | `CloseRequiresUnknownExecution` | encerrar o que não é execução desconhecida |
| `60708` | `Business` | `ExecutionClosed` | causa do encerramento; recusa da `spt` atrasada depois dele |

**Códigos da 4d** [FEAT-validacao-posprocessamento-avaliacao, tabela de erros; TASK-146, Resultado]:

| Código | `Type` | Constante | O quê |
|---|---|---|---|
| `40014` | `Contract` | `PendingDecisionNotAllowed` | a `[50]` decide a pendente fora da crítica com o executor em sucesso no modo pendente, ou decide duas vezes |
| `50205` | `Infrastructure` | `CriticalPostProcessingFailed` | a `[50]` crítica falhou e a transação foi desfeita; é também a causa do estorno automático |

Os `60600` a `60603` ganharam constantes com a emenda da 4a e, desde a 4c-2, o motor também os produz.

**Os códigos que o motor produz são constantes públicas**, num tipo estático do motor, um nome por
código, usadas também pelas fábricas internas de erro. Ficam fora os códigos que a `spt` declara e os do
exemplo. O código novo da 4b em diante nasce na constante, na task que o cria. Mudar o valor de uma
constante depois do 1.0.0 sobe a major; acrescentar uma sobe a minor. [ADR-059]

O tipo é **`BksErrorCodes`**, `public static class` em `Bks.Engine.Sessions.Results`, ao lado do
`BksError`. O nome de cada constante diz o significado, em inglês e PascalCase, sem a natureza nem o
número: `IdempotencyKeyAlreadyRegistered` para o `40008`, `CallCancelledBeforeConfirm` para o `50203`.
Eram 35 constantes na emenda da 4a, 44 com a 4b e a 4c-1, 49 com a 4c-2, e são 51 com a 4d. Entram as do C# e também as do SQL do motor, `50500`, `50600`, `60600` a `60604`, `60708` e `60999`,
que o pacote entrega e o consumidor recebe. O padrão de `DefaultFailureCode` passa à constante do `60999`.
Um teste de arquitetura recusa número de código solto no motor. A lista completa está na regra 90 da
FEAT, e o tipo foi entregue na emenda da 4a. [FEAT-transacao-executor regras 90 e 91; TASK-090, Status]

`[AUTOR]` **A faixa numérica é convenção de organização, não árbitro.** O `type` declarado pela
`spt` manda; o motor não reescreve a classificação de quem ele chama. [COLECAO-DE-ERROS.md §10]

> Isso **revoga** a regra anterior do material, que dizia "se o `type` vier incoerente com o `code`,
> a faixa numérica é a fonte confiável". E a faixa `Business` **não** fica restrita a invariante sob
> lock: é a faixa de negócio da `spt`, e o que se escreve nela é escolha de quem a implementa.
> Que erro de negócio vindo do banco tenda a ser raro — porque a regra roda antes, na aplicação — é
> observação, não restrição de contrato.

### Exceção sem envelope

`[AUTOR]` **Sempre infraestrutura.** Qualquer erro que dispare por mau funcionamento, ainda que
tratado, é de infraestrutura: falha de conexão por credencial errada, timeout, servidor que derruba
o cliente. **O motor nunca infere negócio de uma exceção** — erro de negócio só existe quando veio
declarado, pela `spt` no envelope ou pela aplicação nos steps. [COLECAO-DE-ERROS.md §8]

**Caso especial — timeout no `Execute` não chama `Cancel` às cegas.** Não se sabe se commitou. O
destino já existe: sem linha no log e acima do tempo limite, a chave é `ExecutionUnknown`, e daí só sai
pelo encerramento, sob decisão explícita do consumidor; com linha, a transação é `Executed` e se decide. Cancelar o que talvez não tenha executado é pior
do que assumir o estado desconhecido. O tempo limite no `Confirm` segue a mesma regra, porque um
`Confirm` que chegou a confirmar não pode ser cancelado; os dois deixam a chave em 1. [ADR-053 itens 19
e 21]

**Exceção nunca chega crua ao cliente.** `[AUTOR]` Se a fábrica do envelope, o executor ou um step — a `[50]`
inclusive — lança exceção, o motor a captura e devolve falha tipada `Infrastructure`, com o par
técnico + reportável (§ abaixo). Vale no pipeline e na decisão da pendente. Só o cancelamento do token da
chamada continua propagando; a `OperationCanceledException` que nasce dentro de uma porta é exceção como as
outras. [ADR-023; revisão do 1.0.0, R-02]

**A exceção declarada é o efeito posterior à `spt`.** O que a ação do executor faz depois de a `spt`
do `Confirm` ou do `Cancel` ter respondido não muda o resultado: a exceção vai ao span
(§ O executor). [ADR-029, ADR-039]

### O par técnico + reportável

`[AUTOR]` Para o que **o motor produz**, ele mapeia o retorno da `spt` ao padrão dele. Erro de
sistema entra na coleção de dois jeitos ao mesmo tempo: o **erro técnico**, com mensagem, origem e
código reais; e um **erro de negócio padrão reportável** — "Transação não concluída".
[COLECAO-DE-ERROS.md §11]

Assim o cliente informa o erro de negócio ao usuário e grava o técnico na auditoria interna dele,
sabendo o que gerou o quê. **A mensagem padrão é do motor, fixa, sobrescrevível por configuração.**

Isso não contradiz o princípio: o motor não está classificando negócio alheio — está dizendo "a
transação não concluiu", que é fato do funcionamento dele.

**O par vale em toda saída pública.** `[AUTOR]` Toda falha que sai do motor leva o reportável: a
abertura da sessão, o `Execute`, o modo Evaluate, o `Confirm` e o `Cancel` da pendente, a decisão
repetida, a recuperação, o encerramento e o estorno [TASK-136, Resultado]. **A exceção:** a falha que já traz erro `Business` não ganha o padrão, porque o cliente já
tem o que mostrar. Adotado como no NQuantic, onde é o `60999`. [ADR-023]

### Formato de saída

`[AUTOR]` **O motor devolve sempre a coleção neutra.** Não há modo de erro configurável, e não há
nada de HTTP no componente: quem expõe por HTTP decide o status a partir do `Type`, no lado dele.
[COLECAO-DE-ERROS.md, 2ª rodada de 2026-09-10]

> Uma versão anterior desta consolidação previa dois modos — neutro e HTTP, com `400`/`500`. Foi
> revogado: componente não faz HTTP.

### Origem no código e resultado único

Adotado do NQuantic. [ADR-014]

- **A fonte do erro produzido pelo motor é preenchida pelo compilador ou pelo runtime**:
  `CallerMemberName`/`CallerFilePath`. Ninguém a escreve à mão. Vai
  como evento no span e **nunca ao cliente** (ADR-036 NQ).
- **O erro que a `spt` declara leva a fonte dela.** O tradutor do `p_error` passa o `source` declarado
  por uma fábrica `internal` nomeada do `BksError`; sem `source`, nulo ou vazio, fica a fonte do
  tradutor. O construtor público não muda, e o consumidor não fixa a fonte. A regra 67 ganha teste no
  `BksError.Source` e no span. A fábrica, e não a sobrecarga do construtor que o ADR-056 nomeia, é a forma:
  o construtor público já aceita dois `string` opcionais. [ADR-056, FEAT-transacao-executor regras 67 e
  88]
- **Há um só tipo de resultado.** No NQuantic o `nq-sec-sdk` tem um `NqResult` próprio e o motor
  traduz um no outro. Aqui a segurança está no motor, e os erros dela entram na mesma coleção.

**Erro de segurança.** `[AUTOR]` [ADR-017]

| O que falhou | `Type` | Faixa |
|---|---|---|
| identidade recusada | `Security` | 70000–79999 |
| autorização negada | `Security` | `70002` [FEAT-transacao-executor regra 63] |
| segredo indisponível | `Infrastructure` | 52xxx, como no NQ |
| falha de cifra | `Infrastructure` | 52xxx, como no NQ |

- **Por que `Security`:** quem expõe decide o status pelo `Type`, então com ele a API mapeia para
  401/403 sem olhar o código. Se a negação saísse como `Infrastructure`, viraria 500 e dispararia a
  métrica de erro técnico.
- **Um código por capacidade:** o motivo real da recusa vai só para a auditoria. O cliente recebe o
  mesmo código qualquer que seja o motivo, para que a resposta não vire oráculo.

---

## Sessão e configuração

| Decisão | Fonte |
|---|---|
| Sessão partida: options (estático, singleton) + sessão (por unidade de trabalho) | ADR-001, ADR-039 |
| `IBksSessionFactory.OpenAsync` devolve `BksResult<IBksSession>`; `IBksSession` é `IAsyncDisposable` e o descarte fecha a conexão e o escopo | ADR-039 |
| a sessão abre um escopo do contêiner; executor e etapas vivem nele | ADR-039 |
| ~~escopo `Scoped` ou `Singleton`~~ — sai `BksSessionScope`; API e Worker abrem uma sessão por unidade de trabalho | ADR-039 supersede ADR-001 |
| Vocabulário genérico: `UserId`, `DeviceId`, `ApproverId?`, `Channel?` | ADR-001 |
| `UserId`, `Channel` e `ApproverId` preenchidos pelo `IBksIdentityResolver` na abertura da sessão | ADR-017, ADR-038 |
| Configuração pelo host; a connection string e demais segredos vêm da porta de segredo, cuja fonte padrão é o que foi setado nas options | ADR-001, ajustado por ADR-017 |
| Abertura de sessão sem I/O próprio | ADR-001 |
| Data de referência resolvida por porta opcional, **uma vez, na abertura da sessão**; sem provedor, fica nula | ADR-001, ADR-047 |
| `OpenAsync(BksRequestHeader header, CancellationToken ct)`: o host entrega o cabeçalho, e a cascata de abertura o confere | ADR-047 |
| Chave de idempotência vive **na transação**, não na sessão: parâmetro opcional de `ExecuteAsync`, exigido só no código com `uses_idempotency`, sem geração automática | ADR-003, ADR-053, ADR-054 |
| Uma conexão por sessão; o uso concorrente da mesma sessão é recusado com `40009` | ADR-053 item 10 |

**A connection string saiu das options.** `[AUTOR]` Ela vem **só da porta de segredo**, pedida por
sessão, como no passo 4 da cascata do NQuantic. **O que for setado nas options como dado sensível é
registrado num secret:** o adaptador padrão da porta é um repositório em memória, preenchido na
composição, sem I/O. O tipo do segredo não revela o valor no `ToString`. [ADR-017]

Exemplo: numa rotação de senha, com cofre o valor novo vale na próxima sessão; com a fonte padrão, vale
na próxima subida. O contrato do motor é o mesmo nos dois casos.

**A composição recebe as options prontas.** `[AUTOR]` `AddBksEngine(BksEngineOptions options)`; o
consumidor as liga com `GetSection("Bks").Get<BksEngineOptions>()`, que é do host. Um `Action<T>` não
atribui propriedade `init`, e as options são `record`: a forma cede, a imutabilidade fica (§ Quando um
detalhe de linguagem parece bater numa regra). `AddBksEngine` valida na hora e recusa com
`BksCompositionException`, nomeando a propriedade; a segunda chamada também recusa. [ADR-047]

| Propriedade | Padrão | Regra |
|---|---|---|
| `TenantId` | — | `required`, não vazio |
| `Database` | `BksDatabase.PostgreSql` | valor do enum |
| `ConnectionSecretName` | `"ConnectionString"` | não vazio |
| `Secrets` | vazio | dicionário nome → valor, ligado do `IConfiguration` |
| `DefaultFailureMessage` | `"Transação não concluída"` | não vazio |
| `DefaultFailureCode` | `60999` | entre 60000 e 69999 |

**Saem** `ConnectionString`, `SessionScope` e **`UserId?`**: o Worker põe o próprio usuário no
cabeçalho. [ADR-039, ADR-047]

**O cabeçalho.** `[AUTOR]` A sessão abre a partir de `BksRequestHeader`, `readonly record struct` em
`Bks.Engine.Sessions`, que não valida no construtor: [ADR-047, ADR-048]

```csharp
var header = new BksRequestHeader(deviceId, channel, userId, approverId, credential, headers);
```

O construtor é explícito, e as seis propriedades são `init`, cada uma documentada. O record posicional
do NQ não cabe: a guarda exige documentação XML em todo membro público, e a dos seis parâmetros passaria
do teto de cinco linhas de comentário. Para quem chama, a superfície é a mesma, `with` incluído.
[ADR-048]

A credencial e o dicionário ficam para um resolver do consumidor ou para a API-ACL; o host confiável
usa os valores já resolvidos. A chave de idempotência não está no cabeçalho, porque é da transação.

**A abertura é uma cascata; o primeiro passo que recusa encerra**, e o escopo é descartado antes de
responder. Toda recusa leva o par técnico + reportável. [FEAT-composicao-e-sessao, ADR-047]

| # | Passo | Recusa |
|---|---|---|
| 1 | `DeviceId` não vazio | `Contract` `40001` |
| 2 | abre o escopo do contêiner | — |
| 3 | identidade pela porta | `Security` `70001` |
| 4 | tenant da identidade igual ao das options | `Security` `70001` |
| 5 | string de conexão pela porta de segredo | `Infrastructure` `52001` |
| 6 | política de conexão do banco da chave | `Infrastructure` `52002` |
| 7 | data de referência, se houver provedor | `Infrastructure` `52003` |
| 8 | gera o `CorrelationId` da sessão | — |

Exceção lançada por uma porta vira `Infrastructure` `50001`, o cancelamento que nasce dentro dela incluído;
só o cancelamento do token da chamada propaga, e o escopo da abertura é descartado nos dois casos. [commit
`143f788`]

Três candidatos foram descartados: `Environment`, rotas e credencial, e `ProductCode`. [ADR-001]

---

## Portas outbound

| Porta | Papel | Obrigatória | Adaptador entregue |
|---|---|---|---|
| `IBksReferenceDateProvider` | resolver a data de referência, na abertura da sessão, a partir da identidade | não | nenhum; é do consumidor |
| `IBksIdentityResolver` | o `BksRequestHeader` — credencial opaca e cabeçalhos inclusive — vira `BksIdentity` | sim | "host confiável" |
| `IBksAuthorizer` | `AuthorizeAsync(identity, transactionCode, action, ct)`: a identidade pode executar o código com a máscara pedida? Devolve `BksResult<bool>` [ADR-053] | sim | "host confiável", que sempre autoriza |
| `IBksSecretProvider` | `GetSecretAsync(name)`, `GetConnectionStringAsync()`, devolvendo `BksResult<BksSecret>` | sim | repositório em memória com `Secrets` das options; a conexão é o segredo `ConnectionSecretName` [ADR-047] |
| `IBksCipher` | cifrar, decifrar e verificar | não | **nenhum na primeira versão**; AES-SIV em fase posterior. Fora da 4a: nenhum marco do 1.0.0 o usa ainda [ADR-053 item 6] |
| `IBksIdempotencyCache` | `FindAsync`: o desfecho final de uma chave, antes do banco | não | nenhum no pacote; a API de exemplo traz um em memória [ADR-040] |

**Portas internas**, em `Internal/Ports/`, que a suíte dubla e o consumidor não vê [ADR-039, ADR-040]:
o runner da `spt`, a leitura do catálogo, a leitura do log e o armazenamento da chave de idempotência. A
leitura do log é a `ITransactionLogReader`, pelo NSU, pela chave e com a trilha. [TASK-125 e TASK-136,
Resultado]
Saem do público, na colheita do 3.0.0, a porta de runner e a conexão. A abertura da
sessão não tem porta interna de escopo: usa `IServiceScopeFactory` direto, como o `NqSessionFactory`.
[ADR-048]

Não há porta de publicação de evento. [ADR-002]

**Portas de sessão e portas de transação.** `[AUTOR]` A identidade, o segredo e a data de referência
rodam na abertura da sessão, quando o contexto da transação ainda não existe: recebem o cabeçalho ou a
identidade. A autorização roda por transação, antes do catálogo, e recebe a identidade, o código e a máscara, não
o contexto da transação [ADR-053 item 17]; a cifra fica para depois da 4a. O
consumidor troca uma porta com `AddBksIdentityResolver<T>()`, `AddBksSecretProvider<T>()` e
`AddBksReferenceDateProvider<T>()`, encadeados no `AddBksEngine`, com o tempo de vida que declarar.
[ADR-047]

**`BksSecret` não revela o valor:** `ToString()` devolve `***`, e o valor sai só por `Reveal()`. Nenhum
erro, span ou atributo carrega o valor. [ADR-017, ADR-047]

---

## Segurança

`[AUTOR]` Sem integração com Conjur e sem identity provider específico (Keycloak, CyberArk). No
futuro haverá uma **API nativa**, construída à parte, que fará o papel de **ACL**, para que o motor
seja agnóstico. O motor precisa **permitir a injeção de auth** como o `nq-sec-sdk` faz — mas tudo
**concentrado no `bks-motor-sdk`**, não em dois componentes. [ADR-017]

**Isto diverge do NQuantic de propósito.** Lá o motor não tem porta de auth: a API valida o bearer e
passa ao motor só valores já resolvidos (ADR-013 NQ).

| Momento | O que acontece |
|---|---|
| abertura da sessão | o `IBksIdentityResolver` devolve a `BksIdentity` (subject, tenant, roles, scopes, claims) e preenche `UserId`, `Channel` e `ApproverId` |
| antes do `[10]`, por transação | o `IBksAuthorizer` decide; a recusa encerra antes de qualquer step |
| até a ACL existir | adaptador "host confiável": aceita a identidade já resolvida pelo host — `Subject` é o `UserId` do cabeçalho, sem ele recusa — e autoriza tudo [ADR-047] |
| quando a ACL existir | adaptador HTTP numa área própria do `Bks.Engine`, confinada pela guarda de fronteira [ADR-033] |

Duas regras vêm das falhas do `nq-sec-sdk`:
- **`BksIdentity` tem construtor público.** No NQ o `NqValidatedToken.Create` é `internal`, e um
  adaptador externo não consegue construí-lo.
- **Nenhum registro faz I/O.** O `EnsureProviderIsReachable` do NQ faz I/O síncrono no registro.

**O que mais vem do `nq-sec-sdk`:**
- guarda de composição, com exceção própria, para erro de montagem — nunca vira resultado;
- política de connection string, por banco, registrada pela composição conforme a chave [ADR-035]. A do
  PostgreSQL recusa string que não se lê ou sem `Host` e `Database`, e recusa `SSL Mode` `Disable`,
  `Allow` e `Prefer` salvo com `Host` `localhost` ou `127.0.0.1` [ADR-047];
- portas de auditoria cujas assinaturas não aceitam valor sensível;
- porta de cifra no contrato desde a primeira versão, com o AES-SIV (RFC 5297, sobre a biblioteca
  base) numa fase posterior; o parâmetro de instituição vira tenant.

**O que não vem:** Conjur e fallback de cofre, mapeamento de claims por provider, validador JWT
próprio, HSM, licença, SQLCLR.

[ADR-017]

**Quem pode agir sobre uma transação depois da execução.** A 4c-2 fixou três regras, cada uma com a
autorização do código antes. [ADR-062 itens 1 a 3; FEAT-recuperacao-estorno regras 2, 20 e 28]

| Operação | O que o motor confere | O que não confere |
|---|---|---|
| decisão da pendente | o cabeçalho da execução: usuário, dispositivo, canal e chave, e o aprovador quando houve; `60700` nomeia o campo | — |
| recuperação | a autorização do código para a sessão, no tenant; o canal na busca pela chave | quem executou: a sessão autorizada no código lê o cabeçalho e o gravado |
| encerramento | o usuário e o dispositivo gravados na chave, com `60700`; o canal pela leitura, que não acha a chave de outro canal | — |
| estorno | a autorização do código de estorno | quem fez a original; o back-office a identifica pelo NSU e pelo código |

O encerramento conferindo só tenant, canal, código e chave foi descartado: outro usuário do canal que
soubesse a chave poderia encerrá-la. O estorno sem conferência de dono foi reconfirmado pelo autor em
2026-12-07, depois do achado de acesso a objeto de outro usuário. As recusas `60706` e `60600` não dizem
se a transação existe em outro tenant ou código, para a resposta não virar oráculo. [ADR-062,
Alternativas; `STATUS.md`, decisões de 2026-12-07; FEAT-recuperacao-estorno regras 3 e 31]

**O banco separa o dono do papel de runtime.** O dono roda `bks.spx_grant_runtime(p_role)` no deploy: as
rotinas do motor passam a `SECURITY DEFINER` com `search_path = pg_catalog, bks, pg_temp`, e o papel com que
a aplicação conecta fica só com leitura e execução. Reaplicar os scripts desfaz parte da concessão, e a
procedure precisa rodar de novo. [revisão do 1.0.0, R-07; `app/sql/README.md`]

---

## Recuperação e estorno

**Depois da execução, o motor apura o estado de uma transação, encerra a chave presa e estorna a
confirmada.** As quatro rotas são do motor, não actions da `spt`. A recuperação não decide nada:
confirmar, cancelar, encerrar ou estornar é escolha do consumidor, e a varredura das órfãs é do host.
Entregues na 4c-2, em 2026-12-07. [ADR-003, ADR-062; FEAT-recuperacao-estorno, Status]

| Rota em `IBksSession` | Acha por | Devolve | Ordem |
|---|---|---|---|
| `RecoverAsync(transaction, ct)` | `BksTransactionKey`, o par NSU e código, no tenant da sessão | `BksResult<BksTransactionState>` | registro → uso concorrente → autorização → catálogo → leitura |
| `RecoverByKeyAsync(code, idempotencyKey, ct)` | a chave e o código, no tenant e no canal da sessão | `BksResult<BksTransactionState>` | a mesma |
| `CloseUnknownAsync(code, idempotencyKey, ct)` | a chave e o código, no tenant e no canal da sessão | o estado relido depois de encerrar | registro → uso concorrente → autorização → catálogo → chave em branco → leitura pela chave → cabeçalho → estado → conclusão |
| `ReverseAsync<TIn, TOut>(code, original, input, idempotencyKey, ct)` | a original pelo `BksTransactionKey` | `BksResult<TOut>`, com a saída e o NSU do estorno | registro → uso concorrente → autorização → catálogo → ligação → leitura da original → chave → contexto → contrato → `[20]` → executor |

[FEAT-recuperacao-estorno regras 1, 2, 19 e 28, tabela de entidades; TASK-138, Resultado]

A recuperação e o encerramento são um núcleo interno próprio, `RecoveryExecution`, em
`Internal/Pipeline/`, com as regras puras em `RecoveryRules`. Ele reaproveita do `CompleteExecution` o
registro, a marca de uso concorrente, a autorização, o catálogo e o par reportável. O estorno passa pelo
`CompleteExecution` com o modo `Reverse`, e a conferência da original fica num tipo interno, o
`ReversalCheck`. As quatro rotas têm sete saltos ou menos: cinco métodos na recuperação, seis no
encerramento e seis no estorno. [FEAT-recuperacao-estorno regra 36; TASKs 136, 140 e 142, Resultado]

### A recuperação só lê

- **A autorização é a do código.** A recuperação recusa onde a execução recusaria aquele código para a
  sessão, com a máscara da execução completa. O código sem `writes_log` recusa com `40011` antes de ler.
  [FEAT-recuperacao-estorno regra 2; TASK-136, Resultado]
- **A transação ausente, a de outro código e a de outro tenant recusam igual**, com `60706`,
  `TransactionNotFound`, sem dizer qual dos três casos aconteceu. Na busca pela chave, a mensagem diz
  "chave", nunca o valor dela. [FEAT-recuperacao-estorno regra 3]
- **A recuperação não grava** log, chave nem trilha, e não chama a `spt`. [FEAT-recuperacao-estorno
  regra 4]
- **A identidade é o NSU no tenant.** Data contábil, agência e posto não entram na busca. Quem os usa
  guarda no `Context` e traduz para o NSU antes de chamar. [FEAT-recuperacao-estorno regra 5; ADR-062
  item 1]
- A chave concluída ou aguardando decisão sem linha no log não tem estado apurável e recusa com
  `60706`. [`app/dotnet/ARCHITECTURE.md`, seção da recuperação, conferida na TASK-142]

### O estado devolvido

O estado é um **`BksTransactionState`**, `sealed record` em `Bks.Engine.Sessions.Transactions`, criado
só pelo motor. [FEAT-recuperacao-estorno regras 6 a 10; TASK-131, Instrução; TASK-132, Status]

| Membro | O que traz |
|---|---|
| `TransactionSeqLogId` | o NSU; nulo quando não há linha no log |
| `TransactionCode`, `Status` | o código e o `BksStatus` apurado |
| `Header` | `BksExecutionHeader`: `UserId`, `DeviceId`, `ApproverId`, `Channel` e `IdempotencyKey`, sem credencial. Com linha no log, vem do log; sem ela, vem da chave, e o aprovador é nulo |
| `CreatedAt`, `CompletedAt`, `ReferenceDate` | os tempos de criação e de conclusão e a data de referência |
| `ReversalTransactionId`, `ReversalOf` | o estorno que marcou esta transação e, quando esta é um estorno, a original |
| `Recorded` | `BksRecordedExecution`, o mesmo tipo da reidratação: `ReadInput<T>()` e `ReadOutput<T>()` sobre o `Execute` gravado, desserializados só quando chamados; nulo sem linha no log |
| `Steps` | um `BksTransactionStep` por chamada que mudou o estado da chave, em ordem: `Action`, `KeyStatus`, `Code`, `Message` e `At` |
| `AllowedActions` | as `BksAllowedAction` que o estado permite (§ Ciclo de vida da transação) |

O gravado não vai a span nem a log. Os passos trazem **só metadados**, sem payload nem resultado,
porque podem ser grandes e conter dado sensível. A linha de log sem chave tem a lista de passos vazia,
nunca nula. [FEAT-recuperacao-estorno regras 8 a 10; fechado em 2026-09-08]

**Os passos vêm da trilha da chave.** `[AUTOR]` A `bks.fcn_idempotency_attempt` devolve a trilha em
ordem de `sequence` — `action`, `status`, `transaction_id`, `code`, `message` e `created_at` —, e o
motor monta os passos dela. A `spx_recover_transaction` devolve o resto, numa linha só, por parâmetros
de saída. Chamada que não mudou o estado não deixa linha na trilha e não aparece nos passos. Até a v16
os passos vinham da `bks_transaction_step`, que o ADR-049 tirou. [ADR-051, ADR-049]

**O cabeçalho é com o que o worker do host decide uma órfã.** A órfã com linha no log sai `Executed`, e
`ConfirmPendingAsync` ou `CancelPendingAsync` a decidem com o cabeçalho gravado, venha ela do modo
pendente ou de uma execução completa que caiu entre o `Execute` e o `Confirm`. Nada mudou nas decisões
para isso. A órfã sem linha sai `ExecutionUnknown` e se encerra. [FEAT-recuperacao-estorno regras 7 e
16; ADR-019]

**`CorrelationId` e `IdempotencyKey` respondem a perguntas diferentes:**

| | `CorrelationId` | `IdempotencyKey` |
|---|---|---|
| Quem gera | o motor, ao abrir a sessão | o cliente da aplicação; o motor não gera [ADR-053] |
| Responde | "qual transação é esta?" | "esta requisição já foi processada antes?" |
| Único por | execução — cada tentativa tem o seu | intenção do cliente — tentativas da mesma intenção compartilham |

Num replay o `CorrelationId` é outro e a `IdempotencyKey` é a mesma. No estorno os dois são novos, e
o vínculo com a original é a coluna `reversal_of` do log. [ADR-049]

### A apuração do estado

**`BksStatus` tem os oito estados da máquina**: `Pending`, `Executing`, `Executed`, `Confirmed`,
`Reversed`, `Cancelled`, `ExecutionUnknown` e `CompensationFailed`. Ele passou de planejado a entregue
na 4c-2. [FEAT-recuperacao-estorno regra 14; TASK-132, Status]

**Com linha no log, o estado sai do log e da trilha:** [FEAT-recuperacao-estorno regra 11]

| Log (status, marca) | Trilha | `BksStatus` |
|---|---|---|
| `P`, sem marca | o último passo não é um `Cancel` que falhou | `Executed` |
| `P`, sem marca | o último passo é um `Cancel` que falhou | `CompensationFailed` |
| `C`, sem marca | — | `Confirmed` |
| `P`, com marca | — | `Cancelled` |
| `C`, com marca | — | `Reversed`: com o `ReversalTransactionId` no estorno por transação, nulo no estorno automático |

**Sem linha no log, o estado sai da chave e do tempo limite do código no catálogo:**
[FEAT-recuperacao-estorno regra 12; TASK-136, Instrução]

| Chave | Idade da chave | `BksStatus` |
|---|---|---|
| em andamento | dentro do `timeout_seconds`, ou com ele zero | `Executing` |
| em andamento | além do `timeout_seconds` | `ExecutionUnknown` |
| erro | — | `Cancelled`: falhou antes de commitar o `Execute`, sem compensação, ou foi encerrada |

A idade é medida no banco, pelo `now()` dele, para não depender do relógio da aplicação. Com o tempo
limite zero, que é "sem limite", a execução nunca vira desconhecida. [FEAT-recuperacao-estorno regra 12;
TASK-133, Instrução]

- **`Pending` não sai da recuperação.** A chave em andamento antes do `Execute` e durante a `spt` não se
  distinguem pelo que o banco grava, e as duas saem `Executing`. [FEAT-recuperacao-estorno regra 14]
- **O motor grava o `Cancel` da compensação que falhou.** Em qualquer rota que compensa, o motor grava
  na trilha um passo com a action `Cancel`, o estado atual da chave e o `50204`, sem mudar a chave, pelo
  `p_attempt_only` da `bks.spx_idempotency`. A `spt` não consegue gravá-lo, porque a falha desfaz a
  transação dela. A falha ao gravar o passo vai ao span como evento e não muda o resultado.
  [FEAT-recuperacao-estorno regra 46; ADR-062 item 5; TASK-136, Resultado]
- **Na linha sem chave, `CompensationFailed` não é apurável.** Sem trilha, o `Cancel` que falhou deixa
  o log em `P` sem marca, e o estado devolvido é `Executed`. A limitação está no README do motor.
  [FEAT-recuperacao-estorno regra 13; ADR-062, Consequências; TASK-142, Resultado]

### O encerramento da chave presa

**`CloseUnknownAsync` fecha como "não executada" a chave de uma execução que caiu antes de gravar o
log.** Sem ele, o reenvio dessa chave receberia `40010` para sempre. [FEAT-recuperacao-estorno,
Objetivo; regra 19]

- **A chave grava quem a abriu.** Quando a chave nasce em andamento, a `bks.spx_idempotency` grava o
  usuário e o dispositivo da sessão em `user_id` e `device_id`, e nunca os muda depois. Não há chave
  anterior a migrar, porque nenhum schema foi publicado. [FEAT-recuperacao-estorno regras 18 e 38;
  ADR-062 item 2; TASK-134, Resultado]
- **O cabeçalho do encerramento é o da chave.** O motor compara o usuário e o dispositivo da sessão com
  os gravados na chave, nessa ordem, e a primeira diferença recusa com `60700`, nomeando o campo sem os
  valores. O canal não é conferido à parte: a leitura pela chave já usa o canal da sessão, e a chave de
  outro canal não é achada, com `60706`. A FEAT previa o canal no `60700`; o TEST e a entrega ficaram
  com o `60706`. [FEAT-recuperacao-estorno regra 20; TEST-recuperacao-estorno cenário 11; TASK-138,
  Resultado]
- **Só a `ExecutionUnknown` é encerrada.** O `Executing` ainda dentro do tempo limite, toda transação
  com linha no log e a chave já encerrada recusam com `60707`, `CloseRequiresUnknownExecution`, que
  nomeia o estado apurado. [FEAT-recuperacao-estorno regras 21 e 23]
- **O encerramento conclui a chave com erro, com a causa `60708`**, `ExecutionClosed`, `Business`, "execução
  encerrada sem gravação". Ele não chama a `spt` nem grava log. A trilha ganha um passo com a action
  `Execute`, a que ficou sem desfecho, porque a máscara não tem action de encerramento. O reenvio da
  chave passa a devolver `60708`, e a rota devolve o estado relido, `Cancelled`.
  [FEAT-recuperacao-estorno regras 22 e 23; TASK-138, Resultado]
- **A conclusão é condicional no SQL.** O `p_close_unlogged` da `bks.spx_idempotency` só conclui a
  chave em andamento sem linha em `bks.business_log` do mesmo tenant, canal e chave, tudo sob o
  `FOR UPDATE` da chave. Fora disso não muda nada e devolve `p_rows = 0`. O motor só devolve sucesso se
  a procedure concluiu e o estado relido é `Cancelled` com `60708`; senão devolve `60707` com o estado
  relido. [commit `5515fb5`; TASK-138, correção posterior]

A conclusão condicional fecha um achado de segurança: a `spt` atrasada que gravasse a linha entre a
apuração e a conclusão deixava a chave encerrada com efeito gravado, e o motor respondia sucesso. Duas
chamadas simultâneas na mesma chave encerram uma vez; a outra recebe `60707` com `Cancelled`.
[TASK-138, correção posterior; TEST-recuperacao-estorno borda `E4`]

**A `spt` atrasada não grava depois do encerramento.** A etapa 1 do `Execute` na
`bks.spx_log_transaction` lê a chave com `FOR SHARE` e não insere a linha quando a chave existe e não
está em andamento: devolve `p_rows = 0`. O template da `spt` recusa então com `60708` e desfaz a
transação. A chave ausente insere como antes, porque o motor sempre grava a chave antes da `spt`. As
`spt` do exemplo que gravam log seguem o template; as consultas ficam como estavam.
[FEAT-recuperacao-estorno regra 24; TASK-134, Resultado; TASK-141, Resultado]

### O estorno

Estorno de transação confirmada é **transação nova**, com identidade própria, referenciando a
original e marcando-a `Reversed`. Tem `spt` própria, que roda o `Execute` com o `reversal_of` da
original; a `spt_sample_note_reversal` é o exemplo. O ADR-003 o fazia reusar o `Cancel` da `spt`
original; isso ficou só para o estorno automático, abaixo. [ADR-003, ADR-049, FEAT-esquema-sql regra 23]

**O estorno é operação do motor, `ReverseAsync`, e roda só no modo completo:** executa e confirma numa
requisição. Ficam fora o estorno no modo pendente e o estorno parcial, que é regra da `spt` de estorno.
[FEAT-recuperacao-estorno regra 25, Fora de escopo; ADR-062 item 3]

**O código de estorno declara no registro qual código desfaz**, com `.Reverses(code)` no
`BksTransactionBuilder` (§ Registro por código). Ninguém declara isso no banco. [FEAT-recuperacao-estorno
regras 26 e 27; ADR-062 item 3]

| Chamada | Recusa | Quando sai |
|---|---|---|
| `ExecuteAsync` ou `ExecutePendingAsync` de um código de estorno | `40013`, `ReversalRouteMismatch` | na admissão, antes da autorização, para a chave em branco não recusar antes com `40007` |
| `ReverseAsync` de um código sem `.Reverses` | `40013` | depois do catálogo |
| `ReverseAsync` com a original de código diferente do ligado | `40012`, `ReversalOfOtherCode` | antes de ler o log |
| `ReverseAsync` de um código de estorno sem `writes_log` | `40011` | antes de ler o log |

Nenhuma dessas recusas chama a `spt`. Estornar o próprio estorno recusa com `40012`, e não com o `40013`
que o TEST previa: a chave da original leva o código de estorno, diferente do ligado.
[FEAT-recuperacao-estorno regras 29 e 30; TASK-140, Resultado; TEST-recuperacao-estorno borda `E2`]

**O estorno não confere quem fez a original.** `[AUTOR]` A autorização é a do código de estorno, e o
estorno não exige o cabeçalho da original, porque é transação nova, normalmente feita por outro
operador. O back-office identifica a original pelo NSU e pelo código. O autor reconfirmou isso em
2026-12-07, depois do achado de acesso a objeto de outro usuário na revisão automática.
[FEAT-recuperacao-estorno regra 28; ADR-062 item 3; `STATUS.md`, decisões de 2026-12-07]

**O motor confere a original antes de chamar a `spt`**, pela mesma leitura da recuperação, no
`ReversalCheck`, depois do catálogo e antes da chave. As recusas são as da `bks.spx_reverse_transaction`,
agora também com origem `Engine`: `60600` para a original ausente, de outro código ou de outro tenant;
`60601` para a original que é estorno; `60602` para a não confirmada; `60603` para a já estornada. A
conferência poupa a chamada. **A `spt` continua guardando sob lock** e recusa com as mesmas razões se a
original mudou entre a leitura e a chamada, com origem `SqlBusiness`. A FEAT e o TEST chamam essa origem
de `Spt`, que o enum não tem. [FEAT-recuperacao-estorno regra 31; TASK-140, Resultado; TASK-143,
Resultado, `CA-20`]

**O reenvio de um estorno concluído não é recusado pela conferência.** Como a conferência vem antes da
etapa da chave, o reenvio teria `60603`. Só nesse caso o `ReversalCheck` lê a chave pelo
`ITransactionLogReader` e deixa passar quando a linha dela é um estorno desta original, do mesmo código.
A etapa da chave devolve a primeira resposta, sem a `spt`. [TASK-140, Resultado;
TEST-recuperacao-estorno borda `E5`]

**O NSU da original viaja no contexto.** O motor põe o NSU em `BksTransactionContext.ReversalOf`, nulo
fora do estorno, e em `reversal_of` no `p_context` de toda chamada do estorno, a compensação inclusive:
`{"bks": {"rule_in_spt": <valor>}, "reversal_of": <NSU>}`. A assinatura da `spt` não muda. A `spt` de
estorno lê `p_context ->> 'reversal_of'`, grava a linha com o `reversal_of` e marca a original no
`Execute`. [FEAT-recuperacao-estorno regra 32; ADR-062 item 3; TASK-134 e TASK-140, Resultado]

**Depois da conferência, o estorno é uma transação como as outras.** Ele usa idempotência se o código
declarar, e compensa a falha depois do `Execute` com o `Cancel`, que desfaz a marca. O sucesso devolve a
saída e o `TransactionSeqLogId` do estorno. O `Confirm` padrão não aceita saída nula: a `spt` de estorno
que não devolve `p_payload_out` exige sobrescrever o `ToConfirmMessage` do envelope.
[FEAT-recuperacao-estorno regra 33; TASK-140, Resultado]

**A linha de log sem chave é estornada como qualquer outra:** a original é achada pelo NSU, e a chave
nunca é lida na conferência. [FEAT-recuperacao-estorno regra 35]

**A marca na original entra no `Execute` do estorno.** `[AUTOR]` A `spx_reverse_transaction` grava
`reversed_at` e `reversal_transaction_id` na original no `Execute` do estorno, e o `Cancel` do estorno
desfaz a marca. A marca só pega original confirmada e não estornada; o desfazer só pega a original
marcada por aquele estorno. Enquanto o estorno está pendente, a original aparece como em estorno, como
no NQ. Até a v16 a marca entrava no `Confirm` do estorno (ADR-026), e cancelar o estorno pendente não
tocava a original. `Reversed` segue terminal. [ADR-049, ajusta ADR-026] A regra de quando estornar é de quem
escreve a `spt` de estorno; o motor fixa o contrato da rotina dele, porque a projeção de `Reversed`, a
recuperação e a recusa de "cancelar a estornada" leem essa marca. [ADR-026]

**O estorno automático é a outra forma de chegar a `Reversed`.** `[AUTOR]` Quando a `[50]` crítica
falha depois do `Confirm`, o motor desfaz a própria transação pela ação `Cancel` da `spt` com
`p_expected_status` igual a `Confirmed`, sem transação nova nem rotina nova. A marca fica com
`reversed_at` preenchido e `reversal_transaction_id` nulo: a referência nula distingue o estorno
automático do estorno por transação, e o índice único parcial do estorno ativo não o enxerga. A
recuperação a apura como `Reversed` sem referência. [ADR-030, ADR-063; FEAT-validacao-posprocessamento-avaliacao
regras 21 e 23]

**A etapa 1 do `Cancel` recebe o estado esperado.** `[AUTOR]` Com `Executed`, ou sem valor, faz o que
fazia: só marca a linha em `P` sem marca. Com `Confirmed`, só marca a linha em `C` sem marca. Outro valor
lança `22023`. Nos dois casos, a linha não achada devolve `p_rows = 0`, e o template recusa com `60701`. A
etapa 2 sobre a confirmada grava a saída e os erros em `info_cancel` e mantém o `completed_at` da
confirmação. A v27 deixava em aberto como o estorno automático marcaria a confirmada; o ADR-063 fechou:
pelo mesmo `Cancel`, ampliado. [ADR-063; FEAT regras 22 e 24; TASK-148, Resultado]

**O template da `spt` tem dois ramos no bloco `Cancel`**, pelo `p_expected_status`: `Executed` desfaz a
execução; `Confirmed` desfaz a confirmação. Quem escreve a `spt` implementa os dois. O comentário de
contrato do template e o README do SQL dizem isso. [ADR-063; FEAT regra 27]

**A chave concluída com sucesso passa a erro só neste caminho.** `[AUTOR]` A `bks.spx_idempotency` segue
recusando gravar em chave concluída, exceto pelo pedido explícito, o `p_fail_completed`, que a etapa 2 da
`bks.spx_log_transaction` faz quando a linha está em `C`. A trilha ganha um passo com a action `Cancel`, o
estado de erro e `50205`. O reenvio da chave devolve a mesma falha que o cliente recebeu: o erro da `[50]`
e o `50205`, nessa ordem, com o `TransactionSeqLogId`; a chave e o `info_cancel` guardam os dois.
[ADR-063; FEAT regras 25 e 26; TASK-148, Resultado]

**O estorno automático de um estorno desfaz também a marca na original**, que volta a `Confirmed` sem
marca e aceita novo estorno. Para isso, a `bks.spx_reverse_transaction` passou a aceitar o estorno
confirmado que a etapa 1 do `Cancel` já marcou como desfeito, e segue recusando o resto com `60604`.
[FEAT regra 28; TASK-148, Resultado]

**A recuperação lê `CompensationFailed` também na linha confirmada** cujo último passo da trilha é o
`Cancel` com `50204`: o estorno automático que falhou. [FEAT regra 20; TASK-156, Resultado]

**Estorno cancelado não é apagado.** `[AUTOR]` Nenhuma linha de estorno sai do log. A
unicidade "um estorno por original" vale só para o estorno **ativo**: índice único parcial no
PostgreSQL sobre o vínculo com a original, que exclui o estorno cancelado. A original pode ser
estornada de novo depois de um estorno cancelado, e o cancelado fica como histórico. (ADR-067 NQ)
[ADR-026]

Como o estorno não tem modo pendente, ele só é cancelado pela compensação. A falha depois do `Execute`
desfaz a marca, a linha do estorno fica no log, e um novo estorno da mesma original é aceito.
[FEAT-recuperacao-estorno regra 34, `CA-18`]

**As recusas de estorno têm família própria, um código por motivo.** `[AUTOR]` São da
`spx_reverse_transaction`, com o tipo `Business`, como no ADR-066 NQ. Os quatro primeiros também saem do
motor, com origem `Engine`, na conferência antes da `spt`. [ADR-026, ADR-049; FEAT-recuperacao-estorno
regra 31]

| Motivo | Código |
|---|---|
| a transação original não existe, é de outro código ou de outro tenant | `60600` |
| a original já é um estorno | `60601` |
| a original não está confirmada | `60602` |
| a original já foi estornada | `60603` |
| estorno confirmado não se cancela | `60604` |

A recusa da rotina sai em `p_error`, `jsonb` com `type`, `code`, `message` e `source`, e nada muda. A
recusa de cabeçalho divergente é do motor e fica fora desta família.

---

## Escopo transacional e quem compensa

**O processo transacional é todo dentro do SQL.** A `spt` controla o próprio escopo — abre
`BEGIN TRAN`, persiste, grava log e auditoria, testa, e sai por `COMMIT` ou `ROLLBACK`. O motor fica
com o controle de estado, a orquestração do pipeline e a interface para os consumidores, não com o
controle transacional do banco. [ADR-005]

**A base do executor dispara a compensação; como compensar é da `spt` e do executor.** [ADR-005,
supersede ADR-003; ADR-039 supersede parcial do ADR-005]

| Onde falhou | Estado do banco | Quem desfaz |
|---|---|---|
| dentro do `Execute`, com envelope de erro | o `ROLLBACK` da `spt` já desfez; nada commitou | não há o que compensar |
| depois do `Execute` bem-sucedido | commitado | a base do executor chama o `CancelAsync` |
| exceção do executor do consumidor depois do `Execute` commitado, antes do `Confirm` | commitado | a base do executor chama o `CancelAsync` [ADR-054 item 3] |
| chamada cancelada entre o `Execute` e o `Confirm` | commitado | a base chama o `CancelAsync` com um token vivo e a causa `50203`, e relança o cancelamento [ADR-055 item 1, ADR-057] |
| no corpo do `ConfirmAsync`, depois de a `spt` do `Confirm` confirmar | confirmado | ninguém: a falha, a exceção e o cancelamento da chamada vão ao span, e a resposta é sucesso com a saída da `spt`. Só um estorno desfaz a confirmada [FEAT-validacao-posprocessamento-avaliacao regra 39; TASK-150, Resultado] |
| na `[50]` crítica, depois do `Confirm` | confirmado | o motor, pelo estorno automático, com a causa `50205` (§ Steps) [ADR-063] |

A 4a entregou a exceção do terceiro caso sem compensar: ela virava `50002`, e o log ficava executado, sem
`Confirm`. A emenda corrigiu, na TASK-092: a base chama o `CancelAsync` com a causa `50002`, a chave conclui em 3 com
ela, e a resposta é o `50002` com o par reportável. Vale para a exceção da ação `ExecuteAsync` depois da
`spt` e da `ConfirmAsync` antes da `spt` do `Confirm`; depois do commit do `Confirm`, não compensa. Até a
4c-2, o código ainda compensava, ou deixava escapar a exceção, quando o corpo do `ConfirmAsync` falhava
depois da `spt`; a 4d corrigiu. Depois de a `spt` do `Cancel` cancelar, a resposta é a falha que motivou a
compensação, mesmo que o corpo do `CancelAsync` falhe depois. [FEAT-validacao-posprocessamento-avaliacao
regras 39 e 40]

A causa
do quarto caso foi entregue como o `Business` padrão das options, e a emenda a trocou pelo `50203`: a chave do código
com idempotência conclui em 3 com ele, qualquer que seja o `DefaultFailureCode`. O log guarda o código em
`info_cancel -> 'input' -> 'error' ->> 'code'`, onde já guarda o erro da compensação, sem coluna nova.
[ADR-054 item 3, ADR-055, ADR-057, FEAT-transacao-executor regras 85 e 86]

O segundo caso é o que justifica o two-phase: o `Execute` commitou, a transação ficou `Executed`, e
a ação do executor encontrou problema que impede o `Confirm` — a chamada a sistema externo depois do
`Execute`, ou a `spt` do `Confirm` que falhou.

**O erro vai no `Cancel`**, dentro do `@pPayload`, em formato conhecido, sem parâmetro novo, com a
marca de que é compensação. A `spt` grava esse erro com a compensação, para que um replay devolva ao
cliente o mesmo erro caso a primeira resposta não tenha chegado. [ADR-005, ADR-039]

**Fluxo de referência completo** [ADR-039]:

```
[10] Validation      validação pura da entrada (o envelope já foi montado pela fábrica)
[20] Idempotency     só no código com uses_idempotency; grava a chave em 1
[40] Processing      a base do executor conduz:
       ValidateAsync   spt Validate -> traz os objetos
       ApplyRuleAsync  a regra da aplicação; com rule_in_spt, a da spt
                       até aqui NADA foi persistido: sem estado, sem auditoria
       ExecuteAsync    spt Execute
                          BEGIN TRAN
                            persiste + log + auditoria
                          COMMIT   (ou ROLLBACK, e devolve erro)

              sucesso? --- não --> devolve erro. Banco intacto.
                  |
                 sim --> a ação pode chamar sistema externo depois da spt
                             |
              +--------------+--------------+
           tudo ok                    falha depois do Execute
              |                             |
       ConfirmAsync                  a base chama CancelAsync
        spt Confirm                   spt Cancel
        BEGIN TRAN                   BEGIN TRAN
          log + auditoria              compensa + log + registra o erro
        COMMIT                       COMMIT
              |                             |
        efeito depois da spt         efeito depois da spt
        (falha vai ao span)          (falha vai ao span)
              |                             |
        responde sucesso            responde o erro que motivou
[50] PostProcessing  crítica ou não crítica (§ Steps); a crítica que falha
                     depois do Confirm leva ao Cancel com Confirmed -> Reversed
```

Nos dois desfechos o banco fica consistente e a idempotência tem o que devolver num replay —
inclusive o erro.

> **O `try`/`catch` de compensação deixou de ser contrato de uso.** Até a v12, a aplicação envolvia a
> chamada e chamava `Cancel` (ADR-005). Agora a base do executor faz isso; o `README.md` e o template de
> `spt` explicam o bloco `Cancel` e a marca de compensação. [ADR-039]

---

## O que o motor deliberadamente NÃO garante

Registrado como decisão, não como limitação a corrigir: [ADR-003]

- **Commit é irreversível.** O motor garante que dá para compensar; a lógica de compensação é da
  `spt` de cada negócio, na action `Cancel`.
- **Compensação pode falhar.** Termina em `CompensationFailed`, o processamento para, e o caso exige
  intervenção humana. Não há saída automática. O motor só registra o passo na trilha, para a recuperação
  apontar o caso; na linha de log sem chave, nem isso. [FEAT-recuperacao-estorno regras 13 e 46]
- **Action não implementada é no-op**, não erro. Se a `spt` não tem o bloco daquela action, ela
  retorna sucesso com mensagem em branco e o motor segue. O bitmask só executa o bloco que existe.
  [fechado em 2026-09-08]
- **Compensação não restaura o estado anterior** se outra transação leu e alterou o dado no
  intervalo. É por isso que `Confirm` e `Cancel` existem separados de `Execute`.
- **A `[50]` não crítica pode não terminar.** O motor a dispara em segundo plano e não a reenvia; quando o
  processo para, ela se perde. A fila ou o serviço do host que a garanta fica fora. O README do motor diz
  isso. [ADR-064 item 2; FEAT-validacao-posprocessamento-avaliacao regra 14, Fora de escopo]

---

## Telemetria

`[AUTOR]` **O cliente compõe a telemetria pelo motor, e o motor mede.** Isso enriquece a capacidade do
motor e é transparente para o cliente, mas é configurável: sem a chamada, nada é coletado. Revisa a
"telemetria emitida, não exportada" do motor NQuantic (NQ), ADR-032 NQ, que o ADR-014 tinha adotado. (ADR-051 NQ)
[ADR-020, ADR-022]

| Chamada | O que faz |
|---|---|
| `AddBksEngine` | declara a fonte de spans e o medidor do motor, **sem criar provider**. Sem telemetria composta, nada é coletado e nada custa |
| `AddBksEngineTelemetry` | encadeada no `AddBksEngine`: liga o OpenTelemetry, a fonte e o medidor do motor, o que o cliente acrescenta em `Tracing`/`Metrics`, o log e a exportação pelo protocolo do OpenTelemetry (OTLP) |

Forma em .NET:

```csharp
builder.Services
    .AddBksEngine(builder.Configuration.GetSection("Bks").Get<BksEngineOptions>()!)
    .AddBksEngineTelemetry(telemetry =>
    {
        telemetry.ServiceName = "orders-api";
        telemetry.Tracing = t => t.AddAspNetCoreInstrumentation();
        telemetry.Metrics = m => m.AddAspNetCoreInstrumentation();
    });
```

- **Um provider por processo:** os spans do cliente e os do motor saem no mesmo trace.
- **É o cliente quem pede.** Sem a chamada, o motor não liga provider nem exportador.
- **A composição recusa na subida**, com `BksCompositionException`: sem o `AddBksEngine` antes, na segunda
  chamada e com o `ServiceName` vazio. [FEAT-telemetria regra 4]
- Endereço do coletor, amostragem e fila vêm das variáveis padrão `OTEL_*`, definidas pelo deployment. O
  motor não as duplica em option.
- **O recurso dos providers** leva `service.name`, do `ServiceName`, e `bks.tenant.id`, do `TenantId` das
  options do motor: um processo serve um tenant. [ADR-039; FEAT-telemetria regra 3]
- **A chamada à `spt` segue as convenções de banco do OpenTelemetry**; os conceitos do motor seguem com o
  prefixo `bks.`, um nome por conceito. [ADR-039; FEAT-telemetria, decisão do autor de 2026-12-13]

### Os spans

`[AUTOR]` **Cada operação pública da sessão abre o seu span**, `bks.transaction.{operação}`, e só ele
recebe os eventos `bks.error` da falha. Todo span de operação leva `bks.transaction.code` e `bks.channel`;
quando a operação acha ou gera a transação, leva também o número sequencial único (NSU) em
`bks.transaction.id`. [ADR-025; ADR-048; FEAT-telemetria regras 8 e 9]

| Operação | Span |
|---|---|
| `ExecuteAsync` | `bks.transaction.execute` |
| `ExecutePendingAsync` | `bks.transaction.execute_pending` |
| `EvaluateAsync` | `bks.transaction.evaluate` |
| `ConfirmPendingAsync` | `bks.transaction.confirm` |
| `CancelPendingAsync` | `bks.transaction.cancel` |
| `RecoverAsync` e `RecoverByKeyAsync` | `bks.transaction.recover` |
| `CloseUnknownAsync` | `bks.transaction.close` |
| `ReverseAsync` | `bks.transaction.reverse` |

Os spans internos [FEAT-telemetria regras 10 a 15]:

| Span | Onde |
|---|---|
| `bks.session.open` | a abertura da sessão inteira, com `bks.channel` [ADR-047] |
| `bks.session.secret` | a ida à fonte do segredo de conexão |
| `bks.catalog.resolve` | a leitura do catálogo de transação |
| `step.10`, `step.20`, `step.40`, `step.50` | as etapas; o `step.10` e o `step.50` só quando a transação registra a etapa, e o `step.20` só com a idempotência ligada [ADR-054] |
| `bks.idempotency.check` | a consulta ao cache e à chave e o registro, dentro do `step.20` |
| `bks.transaction.read` | a leitura do log pela recuperação, nas decisões, na recuperação, no encerramento e na conferência do estorno |
| `CALL {spt}` | cada chamada de `spt`, span de cliente aberto no `ActionGateway`, com `db.system.name` igual a `postgresql`, `db.operation.name` igual a `CALL`, `db.stored_procedure.name` e a action em `bks.transaction.action` |

O `step.50` leva `bks.postprocessing.critical`. O da não crítica continua filho do span da operação, mesmo
fechando depois dele. O motor não abre span de gravação do log: quem grava é a `spt`.

O `bks.idempotency.check` diz quem respondeu à chave. O `bks.idempotency.outcome` é texto de conjunto
fechado: `registered`, `replayed`, `in_progress` ou `key_conflict`. O `bks.idempotency.replay` marca a
resposta de uma chamada anterior. O `bks.idempotency.cache.outcome`, `hit`, `miss` ou `failed`, só aparece
com cache. A falha do cache vira evento `bks.error`, sem a mensagem. [ADR-040; FEAT-idempotencia-replay-cache
regras 31 e 32; FEAT-telemetria regra 20]

Quando a `[50]` crítica falha e o motor desfaz a transação, o span da operação ganha o evento
`bks.reversal.automatic`, com `bks.outcome` igual a `Success` ou `Failure`. [FEAT-telemetria regra 16]

Os erros da falha que sai do motor são eventos `bks.error`, um por erro, com `error.type`,
`bks.error.code` e `bks.error.source`; a mensagem não entra. A recusa de identidade leva ao span o motivo,
sem valor sensível; a falha inesperada, só o tipo da exceção. Sem `AddBksEngineTelemetry` e sem ouvinte, o
span não é criado. [ADR-048, FEAT-composicao-e-sessao]

### As métricas

`System.Diagnostics.Metrics`, no medidor do motor. **Os atributos são de conjunto fechado:** NSU, chave,
usuário e dispositivo ficam no span, nunca na métrica, e `error.type` é a natureza do erro, `BksErrorType`,
nunca o código. [FEAT-telemetria regras 17 e 22]

| Instrumento | Tipo | Atributos |
|---|---|---|
| `bks.transaction.duration` | histograma, segundos | `bks.operation`, `bks.transaction.code`, `bks.channel`, `bks.outcome`, `error.type` na falha |
| `bks.session.open.duration` | histograma, segundos | `bks.channel`, `bks.outcome`, `error.type` na falha |
| `db.client.operation.duration` | histograma, segundos | `db.system.name`, `db.operation.name`, `db.stored_procedure.name`, `bks.transaction.action`, `error.type` na falha |
| `bks.idempotency.outcomes` | contador | `bks.idempotency.outcome` |
| `bks.idempotency.cache.failures` | contador | nenhum; o tenant vem do recurso [ADR-040] |
| `bks.postprocessing.reversals` | contador | `bks.transaction.code`, `bks.outcome` |

- **`bks.transaction.duration` mede as oito operações públicas**, recusa incluída. O `bks.operation` vale
  `execute`, `execute_pending`, `evaluate`, `confirm`, `cancel`, `recover`, `close` ou `reverse`. O token
  cancelado sem resultado é medido como `Failure`, com o span em erro. [FEAT-telemetria regra 18; TASK-167,
  Resultado]
- **Na métrica, o código sem registro entra como `unregistered`.** O código vem do chamador, e um valor
  arbitrário por chamada faria a métrica crescer sem limite. O span leva o código como veio.
  [ARCHITECTURE § 9]
- **`db.client.operation.duration` mede cada chamada à `spt`**, a do `Cancel` inclusive. A segunda chamada
  recusada não chega ao runner e não é medida. [FEAT-telemetria regra 19]
- O canal entra na métrica como vem do resolvedor de identidade, como já entrava na abertura da sessão.
  [FEAT-telemetria regra 17]

### O que fica fora

Payload, saída, senha, mensagem de erro e mensagem de exceção não entram em span nem em métrica, e o motor
não escreve log. **A chave de idempotência entra crua** no `bks.idempotency.check`: quem lê os traces pode
reenviá-la e receber a primeira resposta. Por isso o acesso ao backend de traces é controle de segurança
de quem opera o motor, e o README do motor diz isso. [FEAT-telemetria regras 23 e 24]

### A lista de nomes

**Os nomes são constantes públicas de `BksDiagnostics`**: spans, eventos, instrumentos e atributos. A lista
completa, com o tipo, onde aparece e o conjunto de valores quando fechado, está na seção 9 do
`app/dotnet/ARCHITECTURE.md`. Uma guarda de arquitetura confere a lista contra as constantes, nos dois
sentidos, e recusa nome escrito como texto solto no motor. O prefixo `CALL ` do span da `spt` é a exceção
nomeada. [FEAT-telemetria regras 25 e 26; TASK-168 e TASK-169, Resultado]

O valor `postgresql` do `db.system.name` é interno ao motor. A guarda que recusa nome de banco na
superfície pública fora de `Hosting` o barrou como constante pública. [TASK-165, Resultado]

### Pacotes

`OpenTelemetry.Api.ProviderBuilderExtensions`, `OpenTelemetry.Extensions.Hosting` e
`OpenTelemetry.Exporter.OpenTelemetryProtocol`, `1.19.1`, **no próprio pacote do motor** — não num
pacote separado. Os dois últimos o autor aprovou em 2026-12-13. As instrumentações de HTTP e SQL são
pacotes do cliente. [FEAT-telemetria regra 7]

As versões já fixadas fora do OpenTelemetry: `Microsoft.Extensions.DependencyInjection.Abstractions`
10.0.14 e `Npgsql` 10.0.3 no motor; `Microsoft.Extensions.DependencyInjection` 10.0.14 nos testes,
aprovadas pelo autor em 2026-10-28. Para a 4a, `NJsonSchema` 11.6.1 e `Dapper` 2.1.89, aprovadas em
2026-11-17. [PACOTES.md, TASK-029, ADR-053]

**A guarda de fronteira de transporte ganha exceção nomeada.** `[AUTOR]` A guarda continua barrando
HTTP e driver escritos no núcleo e chamados pelo código do motor. O exportador OTLP entra declarado na
baseline de pacotes: o transporte é do SDK de telemetria, e o motor nunca o chama direto.

**A fronteira API × SDK é por papel, não por pacote.** `[AUTOR]` O código que executa transação usa só
a API do OpenTelemetry. O SDK e o exportador só são tocados pela composição da telemetria:
`Bks.Engine.Hosting` (`AddBksEngineTelemetry`). A guarda de pureza confere isso por pasta e
namespace. Ajusta o ADR-013, que traçava a fronteira pelo pacote. [ADR-022]

### Consequências

- O `Program.cs` do cliente não escreve `AddOpenTelemetry`, `AddSource` nem `UseOtlpExporter`.
- **A versão do SDK do OpenTelemetry é a do motor.** Atualizá-la é release do motor, e as
  instrumentações do cliente precisam ser compatíveis.
- **A telemetria se compõe num lugar só.** Compor também por fora, com `UseOtlpExporter`, conflita.
- A Worker que não exporta carrega os pacotes sem usá-los.
- A falha de um exportador não chega à transação, e a telemetria não muda resultado. [FEAT-telemetria
  regra 28]

---

## Vocabulário normativo e guardas

`[AUTOR]` O projeto adota **um léxico fixo mais guardas executáveis que barram violação** — mecanismo
herdado do NQuantic, léxico próprio. Herdar nome sem herdar semântica produziria o pior dos dois: o
motor daqui difere do NQ em pontos já decididos. [VOCABULARIO-E-GUARDAS.md]

Dois traços do desenho valem tal qual:

1. **Cada guarda tem caso positivo e caso negativo.** Não basta "nenhuma violação existe"; há também
   "a guarda detecta uma violação plantada" e "a guarda aceita o que é legítimo". Sem isso, uma
   guarda quebrada passa verde para sempre.
2. **A fonte da verdade é o documento, não o teste.** A guarda lê o documento normativo e compara
   com o que o código expõe.

**Os documentos normativos são dois**, em `docs/canonical/`, e nascem com a FEAT das guardas
[FEAT-guardas-de-arquitetura, ADR-034]:

| Documento | O que lista |
|---|---|
| `VOCABULARIO.md` | uma linha por tipo público, com as colunas `Papel`, `Tipo`, `Namespace` e `Estado` (`planejado` ou `entregue`) |
| `PACOTES.md` | os pacotes aprovados por projeto, as referências permitidas por papel de pasta e a exceção nomeada do OTLP |

Toda FEAT que cria tipo público ou pacote atualiza o documento na mesma entrega; a guarda reprova se
não atualizar. Pacote novo entra no documento antes de entrar no projeto, com aprovação do autor.

**Onde as guardas vivem e quando entram.** `[AUTOR]` Ficam numa **pasta `Architecture/` no projeto
de teste**, `Bks.Engine.Tests`, como no NQuantic. **As dez guardas estão entregues**, inclusive a de
vocabulário, cada uma com os três testes e conferidas por um inventário provado por mutação.
[ADR-018, FEAT-guardas-de-arquitetura]

As três guardas que a colheita do 3.0.0 acrescenta — superfície aprovada, tipo interno no lugar e
espelho da suíte — entraram na FEAT das guardas. [ADR-041, FEAT-guardas-de-arquitetura]

**A lista aprovada e o compilador batem.** A linha é o ID de documentação do C#, confrontado com o XML
do compilador na primeira entrega com tipo público. Campo de nome especial, como o `value__` do enum,
fica fora da superfície; tipo público declara e documenta o construtor sem parâmetros. A documentação
XML do motor é escrita em português. [TASK-031]

### Superfície pública e guardas herdadas do NQuantic

Adotado. [ADR-014, ADR-018]

- **Namespaces pelo papel do consumidor.** Tudo o que não é público fica em `Internal/`, com
  visibilidade `internal`. (ADR-046 NQ)
- **A raiz do projeto fica vazia:** nenhum arquivo de código na raiz. É verificado por guarda.
  (ADR-047 NQ)
- **A sessão é o guarda-chuva** da superfície pública. (ADR-048 NQ)
- **Telemetria composta pelo motor, a pedido do cliente** — § Telemetria. Os atributos não levam
  PII, e o motor não escreve log. (ADR-051 NQ, que revisa o ADR-032 NQ adotado no ADR-014) [ADR-020]

**Guardas de arquitetura a adotar**, vindas do `nq-sdk` e do `nq-sec-sdk`:

| Guarda | O que barra |
|---|---|
| pureza de domínio | `using` fora da lista do papel da pasta; SDK ou exportador do OpenTelemetry fora de `Bks.Engine.Hosting` [ADR-022] |
| fronteira de transporte | HTTP em qualquer pasta; driver de banco fora da pasta do adaptador daquele banco; `Bks.Engine.Internal.Database.*` referenciado fora de `Internal/Database/**` e de `Hosting/**`; o exportador OTLP é exceção nomeada (§ Telemetria) [ADR-033, ADR-035] |
| pureza de porta | porta com caminho síncrono ou tipo de implementação exposto |
| superfície pública | tipo de implementação ou material de chave na API pública |
| baseline de pacotes | pacote fora da lista aprovada, por projeto; a lista do núcleo inclui os três pacotes do OpenTelemetry |
| orçamento de comentário | bloco acima de 5 linhas, marca de severidade, ponteiro para documento ("Ver ARCHITECTURE.md", "Ver README") e código de spec (`[ADR-xxx]`, `CA-xx`, `TASK-xxx`, nome de fase) (ADR-049 NQ) |
| vocabulário | nome fora do léxico normativo |
| superfície aprovada | membro público fora da lista aprovada em `tests/Bks.Engine.Tests/PublicApi/`, ou membro público sem documentação XML [ADR-041] |
| tipo interno no lugar | tipo `internal` de topo fora de `Internal/` (G16 NQ) [ADR-041] |
| espelho da suíte | pasta de `tests/.../Internal/` sem par em `src/.../Internal/` (G15 NQ) [ADR-041] |

**O alcance das guardas.** As guardas de código — pureza, fronteira, superfície, vocabulário e
comentário — inspecionam só `src/Bks.Engine/`. A baseline de pacotes inspeciona todo `.csproj`, a API
de exemplo incluída. [ADR-037]

**Os papéis de pasta.** Com um assembly só, o que cada pasta pode referenciar vem do papel dela, e a
lista de cada papel vive em `PACOTES.md`. [ADR-022, ADR-031, ADR-033, ADR-035, FEAT-guardas-de-arquitetura]

| Papel | Pastas | Referencia |
|---|---|---|
| código que executa transação | todas, exceto `Hosting/**`, `Internal/Session/**` e `Internal/Database/**` | `System.*` e `Bks.Engine.*`, menos `Bks.Engine.Internal.Database.*` |
| contrato JSON Schema | `Internal/Contract/**` | o do primeiro papel, mais `NJsonSchema` [ADR-053] |
| composição | `Hosting/**` | o do papel acima, mais `OpenTelemetry.*`, `Microsoft.Extensions.*` e `Bks.Engine.Internal.Database.*` |
| abertura da sessão | `Internal/Session/**` | o do primeiro papel, mais `Microsoft.Extensions.DependencyInjection` [ADR-048] |
| adaptador PostgreSQL | `Internal/Database/PostgreSql/**` | o do primeiro papel, mais `Npgsql`, `Dapper` e `System.Data.*` |

Banco novo ganha papel próprio, com o driver dele, confinado à sua pasta. **O `dotnet pack` gera um
único pacote com um único assembly**, e isso é critério de aceite da F1.

**Nomes.** `[AUTOR]` [ADR-018]

| Namespace | O que vive ali |
|---|---|
| `Bks.Engine.Hosting` | `BksEngineServiceCollectionExtensions` — `AddBksEngine`, `AddBksEngineTelemetry`, `AddBksTransaction`, `AddBksIdempotencyCache` e as trocas de porta —, options, `BksDatabase`, `BksTransactionBuilder<TIn, TEnvelope, TOut>`, `BksCompositionException` |
| `Bks.Engine.Diagnostics` | `BksDiagnostics`: o nome da fonte de tracing, do medidor e dos instrumentos, e os atributos |
| `Bks.Engine.Sessions` | `IBksSession`, `IBksSessionFactory`, `BksRequestHeader`, `BksIdentity`, `BksTransactionKey` |
| `Bks.Engine.Sessions.Results` | `BksResult<T>`, `BksError`, `BksErrorType`, `BksErrorOrigin` |
| `Bks.Engine.Sessions.Transactions` | `BksTransactionContext`, `BksTransactionEnvelope<TOut>`, `BksEnvelopeSeed`, `BksActionMessage`, `BksAction`, `BksStatus`, `BksExecutionMode`, `BksRecordedExecution`, `BksTransactionState`, `BksExecutionHeader`, `BksTransactionStep`, `BksAllowedAction`, as bases de etapa, `BksExecutor` e `BksTransactionalExecutor`, `BksSptCall<T>` |
| `Bks.Engine.Extensibility` | as portas que o consumidor implementa ou troca: identidade, autorização, cifra, data de referência, segredo (`IBksSecretProvider`, com `BksSecret`) e o cache de idempotência |
| `Internal/` | o que não é público, uma pergunta por pasta: `Session/`, `Pipeline/`, `Contract/`, `Ports/`, `Domain/` e os adaptadores de banco em `Database/` [ADR-035, ADR-039] |

Os tipos da FEAT de composição e sessão estão entregues: 17 tipos `entregue` no `VOCABULARIO.md`.
A 4a leva a `entregue` o `IBksAuthorizer` e os tipos da execução, tira o `BksDirectExecutor` do
vocabulário e deixa o `IBksCipher` `planejado`; o `VOCABULARIO.md` muda na entrega dela.
[FEAT-composicao-e-sessao, FEAT-transacao-executor]

As áreas públicas são essas seis. **Nenhum banco tem área pública**: o único ponto em que o banco
aparece é a chave `BksDatabase`. [ADR-035]

**O `README.md` do componente não cita ADR, spec nem código SDD.** Descreve a estrutura e o papel de
cada namespace, o uso em Minimal API, Controllers e Worker, e fecha com os conceitos do desenho. O
`ARCHITECTURE.md` segue citando ADR. (ADR-049 NQ) [ADR-021]

---

## Perguntas em aberto

Nenhuma. A da v30, sobre a regra 65 da `FEAT-transacao-executor`, o autor respondeu em 2026-12-15:
a regra foi emendada para só o cancelamento do token da chamada propagar.

Das versões anteriores, nenhuma segue aberta. A da v27 perguntava como o estorno automático marca a transação já confirmada. O autor a
respondeu na entrevista da 4d, em 2026-12-10, pelo ADR-063: pelo mesmo `Cancel`, com o estado esperado
`Confirmed` na etapa 1 e um ramo novo no template.

A da v28 perguntava se os códigos de erro entram no `VOCABULARIO.md`, como dizia a regra 43 da 4d. O autor
fechou em 2026-12-13: a menção era engano da FEAT, corrigida nela. Os códigos ficam só em `BksErrorCodes` e
na tabela do `ARCHITECTURE.md`, porque o dicionário lista só tipos públicos.

Fica também uma decisão do autor que não é pergunta do canônico: medir ou não o caminho do desfazer. São
doze métodos entre a sessão e o runner, fora do teto de sete saltos, e a compensação também nunca foi
medida. [TASK-156 e TASK-158, Resultado]

Das perguntas anteriores, a da v20, sobre a fonte do erro que a `spt` declara, o autor respondeu em 2026-12-01 pelo
ADR-056. Na mesma rodada fixou o código da causa do cancelamento, pelo ADR-057, e os nomes públicos da
mensagem e da semente, pelo ADR-058.

As três perguntas que surgiram na consolidação da v20 o autor respondeu em 2026-11-24: a causa do
cancelamento e a origem da aplicação, no ADR-055, e a compensação da exceção depois do `Execute`, que
confirma o ADR-054. As três de empacotamento, que bloqueavam o release, foram fechadas pelo autor em
2026-10-27 [ADR-045]:

| Pergunta | Decisão |
|---|---|
| registro de publicação | NuGet no GitLab Package Registry, publicado pela pipeline na tag; em 2026-12-15 o destino passou ao GitHub Packages [ADR-065] |
| distribuição dos scripts SQL | arquivo compactado anexado à mesma release, com a mesma versão do pacote; a release passou ao GitHub [ADR-065] |
| migração de schema | `migrations/` no artefato, só acrescentadas; `bks.schema_version`; o consumidor aplica as pendentes no deploy; o motor não migra nem confere o schema |

### Artefatos pendentes do release

Não são perguntas: as decisões que os governam estão fechadas, e eles fecham quando forem escritos.
Saíram da lista os valores do estado da chave, os códigos das recusas de estorno e o índice do estorno
ativo, fixados pelo ADR-049, e o template da `spt` e o DDL do log, da chave, da trilha e do catálogo,
entregues pela `FEAT-esquema-sql` em `app/sql/postgresql/`. Com a 4a saíram o código da procedure
inexistente, `50103`, e os da ação sem chamada à `spt` e da segunda chamada, `50201` e `50202`. Com a
emenda, em 2026-12-02, saíram o `From<T>`, o `50203`, a fábrica da fonte da `spt`, o `BksErrorCodes`, o
`Application`, a compensação da exceção do executor e o porquê da chave e da trilha sem chave
estrangeira [TASKs 088 a 105, Status]. Com a 4b, em 2026-12-03, saíram o código do cache crítico, `50301`,
a suíte de conformidade, o cache em memória da API de exemplo e os atributos de telemetria do cache
[TASKs 106 a 117, Status]. Com a 4c-1, em 2026-12-03, saíram os códigos `40011` e `60700` a `60705`
[TASK-119, Status] e as duas decisões, `ConfirmPendingAsync` e `CancelPendingAsync` [TASK-125, Resultado].
Com a 4c-2, em 2026-12-07, saíram a recuperação e o estorno da linha de log sem chave. Ela é recuperada
pelo NSU com passos vazios e estornada como as outras. O `CompensationFailed` dela não é apurável e sai
`Executed`, limitação escrita no README do motor [FEAT-recuperacao-estorno regras 10, 13 e 35; TASK-142,
Resultado]. Com a 4d, em 2026-12-11, saíram o código da `[50]` crítica que falhou, `50205`,
`CriticalPostProcessingFailed`, e a remoção da option `ExecutionTimeout` [TASK-144 e TASK-146, Resultado].
Os nomes do envelope, da semente e do contexto também saíram: `BksTransactionEnvelope<TOut>`,
`BksEnvelopeSeed` e `BksTransactionContext` estão `entregue` no `VOCABULARIO.md`. Com a telemetria, em
2026-12-14, saiu a FEAT de telemetria: os spans das operações, as seis métricas e a lista de nomes
[TASK-171, Resultado]. Com o fechamento, em 2026-12-15, saiu o `outputs/ARCH-bks-motor-sdk.md` [T-20].

| Artefato | Governado por |
|---|---|
| a pipeline de publicação no GitHub Actions, para a versão depois do 1.0.0 | ADR-065, Consequências |

---

## Divergências com skills

Confronto desta versão: a `bks-dotnet-solutions` 3.1, no `prj-bks-kit`, sem mudança desde 2026-12-01 (conferido no
`git log` do kit em 2026-12-15),
contra a 4d e a telemetria entregues. Os aprendizados da 4b, da 4c-1, da 4c-2 e da 4d seguem sem aplicar. A `nqsdk` 4.0.0 não
foi reconfrontada: a `[50]` crítica e o estorno automático já vinham do NQuantic pelos ADR-024 e ADR-030, e
a 4d não mudou o que ela descreve. O modo `base` da skill tem as próprias `BksValidationStep` e
`BksPostProcessingStep`, com outra assinatura; não é divergência, porque descreve o pipeline local, não o
motor.

| Skill | O que diz | O que o projeto concretizou | Classe |
|---|---|---|---|
| `bks-dotnet-solutions` | modo `motor`, `SKILL.md`, regras da declaração com o motor: idempotência é coluna do catálogo e exige log; nada sobre o que o consumidor recebe no reenvio, nem sobre quem gera a chave ou o cache | o reenvio devolve a primeira resposta, sem marca; `40010` para a chave em andamento; `40008` só na corrida e no outro código; a chave é gerada pelo cliente, imprevisível e própria de quem a usa; o cache é opcional, só lido pelo motor e aquecido pelo consumidor, com suíte de conformidade [FEAT-idempotencia-replay-cache regras 6 a 12, 16 a 26 e 42] | **aprendizado** — a skill não previa o reenvio entregue na 4b. Muda no modo `motor`: uma regra que diga ao consumidor o que o reenvio devolve, o que significam o `40010` e o `40008`, que a chave é gerada por quem a encaminha e que o cache é dele, aquecido com o desfecho final e conferido pela suíte de conformidade |
| `bks-dotnet-solutions` | modo `motor`, `SKILL.md`, regra 42: "o adapter só chama `IBksSession.ExecuteAsync(code, input, idempotencyKey, ct)`"; nada sobre o modo pendente nem sobre o nome do NSU | entregues `ExecutePendingAsync` e as decisões `ConfirmPendingAsync` e `CancelPendingAsync`, pelo `BksTransactionKey`, com a reidratação por `Envelope(create, rehydrate)`; o NSU como `TransactionSeqLogId` [FEAT-pendente-decisao regras 1 a 31; ADR-061; ADR-062 item 4; TASKs 123 e 125, Resultado] | **aprendizado** — a skill não previa a 4c-1. Muda no modo `motor`: a regra 42 deixa de restringir o adapter ao `ExecuteAsync`, e uma regra nova diz ao consumidor como usar a rota pendente, decidir pelo NSU e pelo código com o `BksTransactionKey`, escrever o `rehydrate` e ler o `TransactionSeqLogId`. A decisão já roda, e o aprendizado pode ser aplicado |
| `bks-dotnet-solutions` | modo `motor`, `SKILL.md`, regras 42 e 46 e templates 3M a 6M: o adapter só executa; a `spt` nasce do template do motor; nada sobre recuperação, encerramento, estorno nem worker de órfãs | `RecoverAsync`, `RecoverByKeyAsync`, `CloseUnknownAsync` e `ReverseAsync`; o código de estorno registrado com `.Reverses(code)` depois do original, que só roda pelo `ReverseAsync`; a `spt` de estorno lê a original de `p_context ->> 'reversal_of'`, não do payload; toda `spt` que grava log recusa com `60708` a etapa 1 do `Execute` que não inseriu; a varredura das órfãs é do host, que decide a `Executed` e encerra a `ExecutionUnknown` [FEAT-recuperacao-estorno regras 1 a 35; ADR-062; TASKs 136, 138, 140 e 141, Resultado] | **aprendizado** — a skill não previa a 4c-2. Muda no modo `motor`: uma regra para o registro do código de estorno e a `spt` dele, um template de `spt` de estorno que leia o `reversal_of` do contexto, a recusa `60708` no template de `spt` que a skill gera, e, nos padrões de Worker, a varredura de órfãs pela recuperação e pelo encerramento, com a sessão aberta no cabeçalho gravado |
| `bks-dotnet-solutions` | modo `motor`, `SKILL.md`, regra 45 e templates 4M e 6M: "a `[10]` valida só a entrada, sem I/O"; o registro do 6M só tem `.Envelope` e `.Executor`; nada sobre a `[50]`, a avaliação nem os dois ramos do `Cancel` | `.Validation<T>()` sobre `BksValidationStep<TIn>`, com `ValidateAsync(input, ct)` devolvendo `BksResult<bool>`; `.PostProcessing<T>(critical)` sem padrão, sobre `BksPostProcessingStep<TEnvelope, TOut>`, com `ProcessAsync(envelope, outcome, decision, ct)`; a crítica decide a pendente uma vez pela `BksPendingDecision<TOut>`; a não crítica roda em escopo próprio, sem garantia de término; `EvaluateAsync` devolve `BksResult<bool>`; a `spt` do template implementa o `Cancel` com os ramos `Executed` e `Confirmed` [FEAT-validacao-posprocessamento-avaliacao regras 5 a 38; ADR-063; ADR-064; TASKs 146, 152, 154, 156 e 157, Resultado] | **aprendizado** — a skill não previa a 4d. Muda no modo `motor`: o 6M mostra a `[10]` e a `[50]` no registro, com o `critical` escrito; uma regra diz quando a `[50]` é crítica, que a criticidade é do consumidor, que a não crítica não usa a conexão da sessão e pode não terminar, e como a crítica decide a pendente; o adapter ganha a rota de avaliação; a `spt` gerada traz os dois ramos do `Cancel` |
| `bks-dotnet-solutions` | fase 8 e tabela de pastas: `Adapters/Outbound/ObservabilityAdapter/` "sempre", com `AddObservabilityAdapter` no `ServiceConfiguration` e os pacotes `OpenTelemetry.Extensions.Hosting` e `OpenTelemetry.Exporter.OpenTelemetryProtocol` no consumidor; nada sobre o modo `motor` | o motor compõe a telemetria pelo `AddBksEngineTelemetry`, com `ServiceName`, `Tracing` e `Metrics`; os dois pacotes estão no motor; compor também por fora, com `UseOtlpExporter`, conflita [FEAT-telemetria regras 1 a 7; TASK-161, Resultado] | **aprendizado** — a skill não previa a telemetria composta pelo motor. Muda no modo `motor`: sem `ObservabilityAdapter` nem pacote do OpenTelemetry no consumidor; o 6M encadeia o `AddBksEngineTelemetry` no `AddBksEngine`, e a instrumentação do cliente entra por `Tracing` e `Metrics` |
| `bks-dotnet-solutions` | `references/worker-patterns.md`: configuração por `IOptions<T>`, com `AddOptions<T>()` e `ValidateOnStart()` | o motor recebe `BksEngineOptions` pronta, `record` imutável, validada na hora pelo `AddBksEngine`, sem `IOptions<T>` | **exceção** — vale para biblioteca que recebe options imutáveis; a skill segue valendo para API e Worker. Registrada no ADR-047 |

**Os dois aprendizados da v21 foram aplicados** em 2026-12-01 [`outputs/run/divergencias-kit.md`]:
- **`bks-dotnet-solutions`:** as regras 14, 16 e 17 descrevem o modo `txc: "base"`, um pipeline local que
  grava por repositório, e não o motor. Por escolha do autor, o modo `base` ficou como está, e a skill
  ganhou o modo `motor`, com regras próprias, templates tirados da API de exemplo e caso de eval. As regras
  do modo `motor` são as 42 a 49 no kit e as 43 a 50 no `bks-harness`.
- **`nqsdk`:** reescrita para descrever o NQ 4.0.0, a partir da tag `v4.0.0` do NQuantic.

O modo `motor` foi conferido contra o projeto e não diverge. Ele traz a chave opcional no `ExecuteAsync`,
uma base de executor só, as três declarações do catálogo, a regra no `ApplyRuleAsync` ou na `spt`, a
compensação da base e a origem `Application`.

**As regras 21 e 23 da `bks-dotnet-solutions` passaram a valer no motor** com a emenda da 4a: o
`SchemaReader` lê o schema sem bloqueio, e todo `await` do motor leva `ConfigureAwait(false)`, com guarda de
arquitetura [TASK-096, Status]. Eram defeitos do motor, não aprendizado nem exceção, e não são mais
divergência.

No resto a `bks-dotnet-solutions` não diverge: pipeline explícito, sem MediatR, Result Pattern e TXC
por parâmetro continuam como ela prescreve. O span `CALL {spt}` abre no `ActionGateway`, e o adaptador
PostgreSQL não abre span, como pede a `references/stored-procedures.md`.

---

## Glossário

| Termo | Significado neste projeto |
|---|---|
| **Transação** | conforme o contexto: o **handler de um tipo de transação** (o que o consumidor escreve), a linha do log de negócio, ou a transação ACID do banco. O primeiro sentido é o que o autor usa por padrão |
| **`spt`** | stored procedure transacional de negócio, chamada por `CALL`. Grafia `snake_case` no PostgreSQL: `spt_create_user` |
| **`spx`** | stored procedure auxiliar do motor, uma por responsabilidade: log, recuperação, estorno e idempotência. A de log encapsula a de idempotência |
| **TXC** | Transaction Context — identidade e rastreio que atravessam o fluxo por parâmetro, e que viram os parâmetros explícitos do núcleo da `spt` |
| **`fcn`** | function auxiliar de banco. Com `spt` e `spx`, é um dos três prefixos admitidos |
| **`Context`** | parâmetro `jsonb` da `spt` com atributos de domínio do consumidor; o motor transporta e não abre |
| **Catálogo** | `bks.transaction_catalog`: código, versão, `spt`, contratos, ativo, tempo limite e as colunas `writes_log`, `uses_idempotency` e `rule_in_spt` de cada tipo de transação; lido por `SELECT` |
| **`writes_log`, `uses_idempotency`, `rule_in_spt`** | colunas do catálogo, `boolean NOT NULL` sem padrão: decidem o bit `Register`, a `[20]` e se a regra é da aplicação ou da `spt` [ADR-054] |
| **Ponto de regra** | trecho do bloco `Validate` e do `Execute` do template, usado quando o `p_context` traz `rule_in_spt` verdadeiro [ADR-054] |
| **Contrato permanente** | o schema de entrada e resposta é fixo por código; contrato novo, código novo |
| **Runner** | o mecanismo interno que executa as actions pela `spt`; não é porta pública |
| **Executor** | o handler de um tipo de transação: deriva de `BksTransactionalExecutor`, base única para gravação e consulta. A base conduz `Validate → regra → Execute → Confirm`, com `Cancel` no desvio; o consumidor escreve `ApplyRuleAsync`, que o motor não chama com `rule_in_spt` [ADR-054] |
| **`BksSptCall<T>`** | a chamada à `spt` que cada ação do executor recebe, amarrada à action dela; uma chamada por ação |
| **Fábrica do envelope** | `create(seed, input)` e, opcional, `rehydrate(seed, payload)`; funções puras que montam o envelope no registro |
| **Evaluate** | modo que percorre contrato, `[10]`, `Validate` da `spt` e regra sem persistir e sem consumir a chave de idempotência; `EvaluateAsync` devolve `BksResult<bool>` [ADR-064 item 5] |
| **`BksPendingDecision<TOut>`** | o que a `[50]` crítica recebe para decidir a pendente na mesma requisição, uma vez; fora do lugar, `40014` [ADR-064 item 1] |
| **Estado esperado** | `p_expected_status`, que o motor passa ao `Cancel`: `Executed` desfaz a execução e termina `Cancelled`; `Confirmed` desfaz a confirmação e termina `Reversed` sem referência [ADR-063] |
| **Modo pendente** | executa e para depois do `Execute`; a chave aguarda decisão, e `ConfirmPendingAsync` ou `CancelPendingAsync` decidem depois, pelo `BksTransactionKey` [ADR-042] |
| **`BksTransactionKey`** | o par NSU e código que identifica uma transação no tenant: a pendente a decidir, a transação a recuperar e a original do estorno. Chamava-se `BksPendingKey` até a 4c-2 [ADR-062 item 4] |
| **Recuperação** | `RecoverAsync` ou `RecoverByKeyAsync`: devolve o `BksTransactionState` de uma transação, com o estado, o cabeçalho, o gravado, os passos e as actions permitidas; só lê e não decide [ADR-062 item 1] |
| **`BksTransactionState`** | o estado que a recuperação devolve; `BksStatus` com os oito estados e `BksAllowedAction` com `Confirm`, `Cancel`, `Reverse` e `Close` |
| **Execução desconhecida** | `ExecutionUnknown`: chave em andamento, sem linha no log, além do `timeout_seconds` do código; a única que se encerra |
| **Encerramento** | `CloseUnknownAsync`: conclui com o erro `60708` a chave da execução desconhecida, com o mesmo usuário, dispositivo e canal, sem chamar a `spt` [ADR-062 item 2] |
| **Código de estorno** | código registrado com `.Reverses(code)`, que só roda pelo `ReverseAsync` e recebe o NSU da original em `reversal_of` no `p_context` [ADR-062 item 3] |
| **`BksIdentity`** | a identidade resolvida na abertura da sessão: subject, tenant, roles, scopes, claims |
| **Host confiável** | adaptador padrão de identidade e autorização: aceita o que o host resolveu — o `UserId` do cabeçalho vira o `Subject` — e autoriza tudo |
| **`BksRequestHeader`** | o que o host entrega para abrir a sessão: dispositivo, canal, usuário, aprovador, credencial opaca e cabeçalhos |
| **`IBksSecretProvider`** | porta de segredo; o padrão é o repositório em memória com `Secrets` das options. Devolve `BksSecret`, que não revela o valor no texto |
| **API-ACL** | API nativa futura, construída à parte, que fará a camada anticorrupção de identidade e autorização |
| **Step** | etapa do pipeline: `[10]`, `[20]`, `[40]`, `[50]`; o consumidor escreve as suas sobre `BksValidationStep<TIn>` e `BksPostProcessingStep<TEnvelope, TOut>` [ADR-044]. Padroniza a construção do fluxo e é onde a regra de negócio do consumidor roda |
| **Action** | o que a chamada faz no banco: `Validate`, `Execute`, `Confirm`, `Cancel`. Bitmask, com regra de combinação. `Register` é interno ao motor, ligado pela coluna `writes_log` do catálogo [ADR-007, ADR-054] |
| **`c_persists`** | constante do template da `spt`: `true` na que grava, `false` na consulta. A que grava recusa com `50600` a transicionadora sem o bit `Register` [ADR-054, FEAT-esquema-sql regra 21] |
| **Transicionadora** | action que muda o estado da transação: `Execute`, `Confirm`, `Cancel` |
| **Two-phase** | `Execute` deixa em `Executed`; `Confirm` fecha em `Confirmed`. A janela entre os dois é o que permite recuperar e compensar |
| **Journal** | não existe desde o ADR-049; o estado durável fica no log, na chave e na trilha. Até a v16 eram `bks_transaction`, `bks_transaction_step` e `bks_idempotency` |
| **Chave de idempotência** | parâmetro opcional de `ExecuteAsync`, exigido no código com `uses_idempotency`; em `bks.idempotency`, o estado corrente, de 1 a 4 — pendente, concluída, erro, aguardando decisão —, os dados brutos do desfecho e o usuário e o dispositivo de quem a abriu |
| **Trilha da chave** | `bks.idempotency_attempt`: uma linha por chamada que mudou o estado da chave, mais o passo `Cancel` com `50204` que o motor grava quando a compensação falha; fonte dos passos da recuperação e de `CompensationFailed` [ADR-049, ADR-051, ADR-062 item 5] |
| **Log de negócio** | `bks.business_log`, com o id da transação, o status (`P`/`C`) e a marca de estorno (`reversed_at` + `reversal_transaction_id`). **Fonte de verdade do desfecho** |
| **NSU** | identificador sequencial da transação no log de negócio, gerado no `Execute`. Identidade de transação, não vocabulário bancário. No layout da `spt` chama-se `transaction_id`; na API, `TransactionSeqLogId` [ADR-061] |
| **Replay** | segunda chamada com a mesma chave de idempotência, respondida pela etapa `[20]` sem reprocessar, com o resultado original e sem marca no resultado; entregue na 4b. A chave em andamento recusa com `40010` |
| **Cabeçalho da execução** | `UserId`, `DeviceId`, `ApproverId`, `Channel` e chave de idempotência do `Execute`, gravados no log; `Confirm` e `Cancel` precisam repeti-lo |
| **Decisão repetida** | `Confirm` ou `Cancel` pedido de novo sobre transação já decidida; devolve o desfecho da primeira vez, sem chamar a `spt` |
| **`[50]` crítica** | pós-processamento síncrono: a resposta só sai depois dele, e a falha dele depois do `Confirm` leva o motor a estornar automaticamente, com `50205`. A não crítica roda em segundo plano, num escopo próprio, sem garantia de término. O registro declara uma das duas, sem padrão |
| **Estorno automático** | o motor desfaz a transação confirmada pela ação `Cancel` da `spt`, com o estado esperado `Confirmed`, sem transação de estorno, quando a `[50]` crítica falha; termina em `Reversed` sem referência, e a chave passa de sucesso a erro com `50205` [ADR-063] |
| **Efeito posterior** | o que a ação do executor faz depois de a `spt` do `Confirm` ou do `Cancel` responder; a falha, a exceção ou o cancelamento dele vão ao span e não mudam o resultado, entregue assim na 4d |
| **Par técnico + reportável** | o erro técnico real mais o `Business` padrão "Transação não concluída", em toda falha que sai do motor sem erro de negócio |
| **Telemetria composta** | `AddBksEngineTelemetry`: o motor liga o OpenTelemetry a pedido do cliente; sem a chamada, nada é coletado |
| **Compensação** | desfazer por **ação inversa**, não por rollback. Commit é irreversível. Quem chama `Cancel` é a base do executor |
| **Estorno** | compensação de transação já confirmada. Nasce como transação nova, pelo `ReverseAsync`, com `spt` própria, e marca a original no `Execute` dele, com referência cruzada; o motor confere a original antes da `spt` |
| **`BksDatabase`** | a chave das options que escolhe o banco do motor; `PostgreSql` é o padrão e o único valor da F1 |
| **API de exemplo** | `Bks.Engine.Sample.Api`: Minimal API só para teste manual da superfície pública, em três domínios — carteira, academia e clínica —, com SQL de domínio próprio; não entra no pacote |
| **`IBksIdempotencyCache`** | cache opcional na frente do banco, que o motor só lê; responde só desfecho final; aquecido pelo consumidor |
| **Papel de pasta** | o que uma pasta de `Bks.Engine` pode referenciar: código que executa transação, composição ou adaptador de banco; conferido pela guarda |
| **`nq-sdk`** | motor do NQuantic, referência consultável e não normativa. `X:/2brains/repos/w3/nquantic` |
| **`nq-sec-sdk`** | segurança do NQuantic, em componente próprio. Aqui a segurança é absorvida pelo motor |
| **ADR-NNN NQ** | ADR do repositório NQuantic, citado como referência; não é ADR deste projeto |
| **SPA2** | motor de máquina de estados de referência, em VB6 mais SQL. Dele vêm a mecânica de bitmask, a coleção de erros e os dois eixos — **não** o `RAISERROR` |

---

## Hierarquia de fontes

1. **o autor** — decisão de produto e arquitetura
2. **`decisions/ADR-NNN.md`** deste repositório
3. **desenho do `nq-sdk` e do `nq-sec-sdk`** — referência consultável, nunca lei; divergir é
   escolha, não erro. O que a v4 adotou vale pelos ADR-014 a 018; o que a v6 adotou, pelos ADR-019 a
   021; o que a v7 adotou, pelos ADR-023 a 026; o que a v9 adotou, pelos ADR-028 a 030; o que a v13 adotou do 3.0.0, pelos ADR-039, 040 e 042 a 044; o que a v14 fixou na forma da sessão e do exemplo, pelos ADR-046 e 047; o que a v15 alinhou ao NQ 3.x, pelo ADR-048; o que a v17 alinhou ao esquema e ao NQ 3.2.0, pelos ADR-049 e 050; o que a v19 adotou do 4.0.0, pelo
   ADR-054; o que a v20 fechou depois da 4a, pelo ADR-055; o que a v21 fechou antes da emenda da 4a, pelos
   ADR-056 a 058; o que a v22 fechou com o backlog de melhoria, pelos ADR-059 e 060; a v24 registra a emenda da 4a
entregue, sem ADR novo; o que a v26 fechou na 4c-1, pelo ADR-061; o que a v27 fechou na 4c-2, pelo
ADR-062; o que a v28 fechou na 4d, pelos ADR-063 e 064; a v29 registra a telemetria, sem ADR novo; a v30 registra o fechamento do 1.0.0 e a publicação no GitHub, pelo
ADR-065. Nada vale
   por vir do NQuantic
4. **pesquisa técnica** — insumo

Decisão nova que contradiz ADR fechado **atualiza ou marca o ADR como superseded** — nunca o ignora
em silêncio. [LEIA-ME.md, ADR-004]
