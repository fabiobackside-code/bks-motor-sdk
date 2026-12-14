---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-162: Testar os spans das operações, da leitura do log, das etapas e do estorno automático

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — telemetria
**Agente:** testador
**Dependências:** TASK-161
**Status:** Concluída em 2026-12-14

---

## Contexto

Cada operação pública ganha o seu span, a leitura do log ganha o `bks.transaction.read`, as etapas ganham constantes públicas e o estorno automático vira evento. Regras 8, 9, 11 a 16 e 27.

## Instrução

- Cenário 6: as oito operações, sucesso e recusa, com nome, código, canal, `bks.transaction.id` e os eventos `bks.error`.
- Cenário 8: o `bks.transaction.read` filho do span da operação na decisão, na recuperação, no encerramento e na conferência do estorno; nenhum `bks.pending.recover` nem `bks.execution.record`.
- Cenário 9: `step.10`, `step.40` e `step.50` pelas constantes públicas, e `bks.postprocessing.critical` no `step.50`; o da não crítica filho do span da operação.
- Cenário 10: o evento `bks.reversal.automatic` com `Success` e `Failure`, e sem evento quando o pós crítico passa.
- Reescrever, pela regra 27, os testes que esperam `bks.transaction.execute` nas operações que não são a execução.
- Bordas `B2`, a recusa antes de achar a transação, e `B4`, a avaliação.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Diagnostics/OperationSpanTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/RecoveryTests.cs, CloseUnknownTests.cs, ReversalTests.cs — modificar, pela regra 27
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs — modificar

## Critério de aceite

Os testes novos e os reescritos falham por falta do comportamento; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 6, 8, 9 e 10, e as bordas `B2` e `B4`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- `Diagnostics/OperationSpanTests.cs` criado: as oito operações em sucesso e recusa (cenário 6 e borda `B2`). Cobre também a leitura do log sob o span da operação (cenário 8), as etapas pelas constantes públicas e a criticidade do `step.50` (cenário 9), o evento do estorno automático (cenário 10) e a avaliação sem `bks.idempotency.check` (borda `B4`).
- Vermelho pelo motivo certo: 16 erros `CS0117`, só as constantes que faltavam em `BksDiagnostics`.
- Regra 27: nenhum teste existente esperava `bks.transaction.execute` numa operação que não fosse a execução; nada a reescrever aqui.
- `AutomaticReversalTests.CancelRefused` passou a público, para o teste reaproveitar o executor cujo desfazer recusa.
