---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-109: Devolver o código e o desfecho completo da chave e gravar a origem

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — leitura e gravação da chave
**Agente:** implementador
**Dependências:** TASK-108
**Status:** Concluída em 2026-12-02, na segunda tentativa do LOOP-4. A primeira não compilou: o
`CompleteExecution` desreferenciava o desfecho anulável (`CS8602`). A `bks.fcn_idempotency` devolve o
`transaction_code` e o script remove a função antes de criá-la; a porta interna troca o `ReadOutcomeAsync`
pelo `ReadAsync`, que devolve o `KeyOutcome` com estado, código, `TransactionId`, dados brutos e erro; o
`FailAsync` e o `ToCancelMessage` padrão gravam `origin`. Os três dublês da porta acompanharam. Build com
`0 Aviso(s) · 0 Erro(s)`; testes com `total: 667 · falhou: 0 · concluído com êxito: 667 · ignorados: 0`.

---

## Contexto

A leitura interna da chave passa a trazer o desfecho completo, que o reenvio vai usar. Regras 14, 29, 39, 40 da especificação de feature.

## Instrução

- `functions/100-fcn_idempotency.sql`: `transaction_code` no retorno; `DROP FUNCTION IF EXISTS` antes do `CREATE`, porque o tipo de retorno muda; o `COMMENT` atualizado. `migrations/` não muda.
- Porta interna: `ReadOutcomeAsync` dá lugar a uma leitura que devolve um `record` interno com estado, código, `TransactionId`, dados brutos e erro. O `CompleteExecution` usa só o estado, por enquanto.
- `FailAsync` e o `ToCancelMessage` padrão gravam `origin` no erro.

## Arquivos a criar ou modificar

- app/sql/postgresql/functions/100-fcn_idempotency.sql — modificar
- app/dotnet/src/Bks.Engine/Internal/Ports/IIdempotencyStore.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Ports/KeyOutcome.cs — criar
- app/dotnet/src/Bks.Engine/Internal/Database/PostgreSql/PostgreSqlIdempotencyStore.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionEnvelope.cs — modificar

## Critério de aceite

Os cenários 9 e 11 passam; a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 9, 11
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
