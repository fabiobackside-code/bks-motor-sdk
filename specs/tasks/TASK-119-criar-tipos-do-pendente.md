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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 23, na parte dos tipos
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
