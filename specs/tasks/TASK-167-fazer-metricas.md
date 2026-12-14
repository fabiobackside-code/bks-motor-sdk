---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-167: Fazer as métricas

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Build — telemetria
**Agente:** desenvolvedor
**Dependências:** TASK-166
**Status:** Concluída em 2026-12-14

---

## Contexto

Regras 17 a 22.

## Instrução

- `BksDiagnostics`: os nomes dos cinco instrumentos novos, `bks.operation` e os oito valores dele.
- Uma classe interna de métricas do motor, com os instrumentos criados uma vez no medidor `Bks.Engine`, ao lado da da sessão.
- A duração medida no mesmo ponto que fecha o span da operação; a da `spt` no `ActionGateway`; os contadores na etapa da chave, no cache e no desfazer do estorno automático.
- Nenhum atributo fora do conjunto fechado da regra 17; lista aprovada em `PublicApi/` atualizada.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Diagnostics/BksDiagnostics.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/EngineMetrics.cs — criar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ — modificar os pontos de medição
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/ — modificar a lista aprovada

## Critério de aceite

Os testes da TASK-166 passam; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 12 a 17, e a borda `B6`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- `BksDiagnostics`: os cinco instrumentos novos, `bks.operation` e os oito valores dele.
- `EngineMetrics`, classe interna com os instrumentos criados uma vez no medidor do motor.
- `OperationTelemetry` junta o span e a duração da operação; sem relato, como no cancelamento, fecha o span em erro e mede `Failure`. O nome do span sai da operação, `bks.transaction.{operação}`.
- A duração da `spt` no `ActionGateway`, por `TransactionTelemetry.CloseSpt`, para o `Bind` ficar no teto de 30 linhas; os contadores na etapa da chave, no cache e no desfazer do estorno automático.
- Build: 0 avisos, 0 erros. Suíte: 1050 testes, 0 falhas.
