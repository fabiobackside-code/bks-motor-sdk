---
relacionada: [ADR-025, ADR-048, ADR-053, ADR-054]
---
# Task — TASK-079: Testar a telemetria da execução

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-078
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4. Escrito `ExecutionTelemetryTests.cs`, e a
lista aprovada ganhou nove constantes de `BksDiagnostics`: `Step20SpanName`, `Step40SpanName`,
`CatalogResolveSpanName`, `IdempotencyCheckSpanName`, `SptExecSpanName`, `IdempotencyKeyTag`,
`IdempotencyOutcomeTag`, `ProcedureTag` e `TransactionActionTag`. A FEAT fixa os valores, e os nomes
seguem o padrão das constantes que já existem. Como as constantes ainda não existem no código, o teste usa
os valores literais da regra 68. Build com `0 Aviso(s) · 0 Erro(s)`; testes com `total: 448 · falhou: 3 ·
ignorados: 0`:
- os dois casos de spans do cenário 50 falham porque só o `bks.transaction.execute` existe; o teste
  conta só os spans do trace dele, sem os da abertura da sessão;
- a guarda de superfície aprovada falha pelas nove constantes ausentes.

Já passam o evento `bks.error` por erro, sem a sentinela em atributo ou evento, porque o span da operação
os registra desde a TASK-068, e o caso sem ouvinte, porque o motor só cria `Activity` com ouvinte.

---

## Contexto

O motor abre um span por operação da 4a, com os nomes como constantes públicas de `BksDiagnostics`. A
tabela de spans está na regra 68 da FEAT (especificação de feature). `step.20` e
`bks.idempotency.check` só existem no código com `uses_idempotency`. O span `bks.transaction.execute` já
existe desde a TASK-068; aqui entram os internos. As métricas são da FEAT de telemetria.

## Instrução

- Acrescentar à lista aprovada as constantes novas de `BksDiagnostics`: `step.20`, `step.40`,
  `bks.catalog.resolve`, `bks.idempotency.check`, `bks.spt.exec` e os atributos da regra 68.
- **Cenário 50**, unitário, com os dublês: os spans da nota, com idempotência, e da leitura da nota, sem
  idempotência e com três `bks.spt.exec`; os atributos de cada `bks.spt.exec`; o evento `bks.error` por
  erro, com a sentinela fora de todo atributo e evento; e nenhuma `Activity` sem ouvinte.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/Diagnostics/ExecutionTelemetryTests.cs` — criar

## Critério de aceite

O cenário 50 falha porque os spans internos não existem, e a guarda de superfície aprovada falha pelas
constantes ausentes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste, em vermelho: 50
- [x] Os testes que já existiam seguem verdes, salvo a guarda que lê a lista alterada
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
