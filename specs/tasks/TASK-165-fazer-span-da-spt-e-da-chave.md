---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-165: Fazer o span da `spt` pela convenção de banco e o desfecho da chave em texto

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Build — telemetria
**Agente:** desenvolvedor
**Dependências:** TASK-164
**Status:** Concluída em 2026-12-14

---

## Contexto

Regras 10 e 20.

## Instrução

- `BksDiagnostics`: `db.system.name`, `db.operation.name`, `db.stored_procedure.name`, o valor `postgresql`, o prefixo `CALL ` e os quatro valores do desfecho; saem `SptExecSpanName` e `ProcedureTag`.
- `TransactionTelemetry.StartSpt` abre `CALL {spt}` com os atributos; o `ActionGateway` segue sendo o único lugar que o abre.
- A etapa da chave traduz o estado para o texto do desfecho num só ponto, usado depois pela métrica.
- Lista aprovada em `PublicApi/` atualizada.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Diagnostics/BksDiagnostics.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionTelemetry.cs, ActionGateway.cs, IdempotencyStep.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/ — modificar a lista aprovada

## Critério de aceite

Os testes da TASK-164 passam; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 7 e 14, na parte do span, e a borda `B3`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- `BksDiagnostics`: `SptSpanPrefix`, `db.system.name`, `db.operation.name`, `db.stored_procedure.name`, `DbOperationCall` e os quatro valores do desfecho; saem `SptExecSpanName` e `ProcedureTag`.
- O valor `postgresql` ficou interno ao `TransactionTelemetry`: a guarda que recusa nome de banco na superfície pública fora de `Hosting` o barrou como constante pública.
- `StartSpt` abre `CALL {spt}` como span de cliente; o `ActionGateway` segue sendo o único ponto que o abre.
- `IdempotencyStep` decide o desfecho num só ponto, o registro `Claim`, e o marca no span da chave.
- Build: 0 avisos, 0 erros. Suíte: 1032 testes, 0 falhas.
