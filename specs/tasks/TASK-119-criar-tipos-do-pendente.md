---
relacionada: [ADR-039, ADR-042, ADR-053]
---
# Task — TASK-119: Criar os tipos do pendente e as constantes

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — superfície
**Agente:** implementador
**Dependências:** TASK-118
**Status:** Concluída em 2026-12-03, na primeira tentativa do LOOP-4. `BksPendingKey`,
`BksRecordedExecution`, os três modos, a sobrecarga `Envelope(create, rehydrate)` e as sete constantes;
o `VOCABULARIO.md` com o `BksPendingKey` entregue e o `BksRecordedExecution`. Build com
`0 Aviso(s) · 0 Erro(s)`; testes com `total: 726 · falhou: 0 · concluído com êxito: 726 · ignorados: 0`.

---

## Contexto

Os tipos da TASK-118, ainda sem uso nas rotas. Regras 11, 19, 23 e 35.

## Instrução

- `BksPendingKey` em `Bks.Engine.Sessions`; os três modos em `BksExecutionMode`.
- `BksRecordedExecution` em `Bks.Engine.Sessions.Transactions`, criado só pelo motor a partir do `jsonb` gravado, com `EngineJson.Web`.
- A sobrecarga `Envelope(create, rehydrate)` guarda o `rehydrate` no registro; a reidratação usa nas TASKs 125.
- `PendingModeRequiresLog` (`40011`) e `DecisionHeaderMismatch` a `CancelledByDecision` (`60700` a `60705`), origem `Engine`.
- `VOCABULARIO.md`: `BksPendingKey` entregue e os tipos novos.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/BksPendingKey.cs — criar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksExecutionMode.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksRecordedExecution.cs — criar
- app/dotnet/src/Bks.Engine/Hosting/BksTransactionBuilder.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Results/BksErrorCodes.cs — modificar
- docs/canonical/VOCABULARIO.md — modificar

## Critério de aceite

Os testes da TASK-118 passam; a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 23, na parte dos tipos
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
