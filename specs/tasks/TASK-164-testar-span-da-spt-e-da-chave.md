---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-164: Testar o span da `spt` pela convenção de banco e o desfecho da chave em texto

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — telemetria
**Agente:** testador
**Dependências:** TASK-163
**Status:** Concluída em 2026-12-14

---

## Contexto

A chamada à `spt` segue a convenção de banco do OpenTelemetry, e o desfecho da chave passa de número a texto. Regras 10 e 20.

## Instrução

- Cenário 7: o span `CALL {spt}` com `db.system.name`, `db.operation.name`, `db.stored_procedure.name` e `bks.transaction.action`, um por action, o do `Cancel` incluído; sem `bks.procedure` nem `bks.spt.exec`.
- Cenário 14, na parte do span: `registered`, `replayed` pelo banco e pelo cache, `in_progress` e `key_conflict` em `bks.idempotency.outcome`.
- Borda `B3`: o reenvio pelo cache sem span `CALL`.
- Reescrever, pela regra 27, os testes que esperam `bks.spt.exec`, `bks.procedure` e o número do desfecho.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Diagnostics/DatabaseSpanTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/SptSourceTests.cs e os testes da chave que conferem o desfecho — modificar, pela regra 27

## Critério de aceite

Os testes novos e os reescritos falham por falta do comportamento; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 7 e 14, na parte do span, e a borda `B3`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- `Diagnostics/DatabaseSpanTests.cs` criado: o span `CALL {spt}` com os atributos de banco, nas actions Validate, Execute e Confirm, e o do Cancel da compensação (cenário 7); o desfecho em texto nos quatro casos pelo banco (cenário 14, parte do span).
- `IdempotencyCacheTests`: o reenvio pelo cache leva `replayed` e não abre span `CALL` (borda `B3`).
- Regra 27: `RecoveryTests`, `CloseUnknownTests`, `ReversalTests`, `SampleApiSqlTests` e `ExecutionTelemetryTests` passam a esperar o prefixo `CALL ` e `db.stored_procedure.name` no lugar de `bks.spt.exec` e `bks.procedure`.
- Vermelho pelo motivo certo: só `CS0117` das constantes novas.
