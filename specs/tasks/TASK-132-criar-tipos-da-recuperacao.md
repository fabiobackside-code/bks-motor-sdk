---
relacionada: [ADR-049, ADR-051]
---
# Task — TASK-132: Criar os tipos, o modo, a ligação e as constantes

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — superfície
**Agente:** implementador
**Dependências:** TASK-131
**Status:** Concluída em 2026-12-04, na primeira tentativa do LOOP-4. `BksTransactionState`, `BksExecutionHeader`,
`BksTransactionStep`, `BksStatus` e `BksAllowedAction`; o modo `Reverse`; `BksTransactionContext.ReversalOf`;
`BksTransactionBuilder.Reverses(code)` guardando o código no registro; as cinco constantes; o `VOCABULARIO.md`
com o `BksStatus` entregue e os tipos novos. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 802 · falhou: 0 · concluído com êxito: 802 · ignorados: 0`.

Desvio: `BksEngineServiceCollectionExtensions.cs` mudou uma linha, para passar o código do estorno ao registro.

---

## Contexto

Os tipos da TASK-131, ainda sem uso nas rotas. Regras 6 a 9, 15, 26, 32 e 39.

## Instrução

- Os tipos novos em `Bks.Engine.Sessions.Transactions`. `BksTransactionState` e `BksTransactionStep` são
  criados só pelo motor.
- `BksExecutionMode.Reverse` com o próximo valor; `BksTransactionContext.ReversalOf`, nulo por padrão.
- `BksTransactionBuilder.Reverses(code)` guarda o código ligado no registro. A conferência da composição
  entra na TASK-140.
- `ReversalOfOtherCode` (`40012`), `ReversalRouteMismatch` (`40013`), `TransactionNotFound` (`60706`),
  `CloseRequiresUnknownExecution` (`60707`) e `ExecutionClosed` (`60708`), origem `Engine`.
- `VOCABULARIO.md`: `BksStatus` sai de "planejado" para "entregue", e os tipos novos entram.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionState.cs — criar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksExecutionHeader.cs — criar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionStep.cs — criar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksStatus.cs — criar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksAllowedAction.cs — criar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksExecutionMode.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionContext.cs — modificar
- app/dotnet/src/Bks.Engine/Hosting/BksTransactionBuilder.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Contract/TransactionRegistration.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Results/BksErrorCodes.cs — modificar
- docs/canonical/VOCABULARIO.md — modificar

## Critério de aceite

Os testes da TASK-131 passam; a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 23
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
