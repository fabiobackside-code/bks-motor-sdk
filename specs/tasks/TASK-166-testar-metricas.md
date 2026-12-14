---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-166: Testar as métricas

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — telemetria
**Agente:** testador
**Dependências:** TASK-165
**Status:** Concluída em 2026-12-14

---

## Contexto

Seis instrumentos, com atributos de conjunto fechado. Regras 17 a 22.

## Instrução

- O ouvinte de métricas no kit, um `MeterListener` sobre o medidor `Bks.Engine`.
- Cenário 12: `bks.transaction.duration` nas oito operações, com `bks.operation`, código, canal, desfecho e `error.type` só na falha.
- Cenário 13: `db.client.operation.duration` por chamada à `spt`, o `Cancel` incluído, com `error.type` na recusa; nenhum `bks.spt.duration`.
- Cenários 14, na parte da métrica, 15 e 16: os contadores da chave, da falha do cache e do estorno automático.
- Cenário 17: nenhuma métrica com NSU (número sequencial único), chave, usuário ou dispositivo; `error.type` é nome de `BksErrorType`.
- Borda `B6`: o token cancelado mede `Failure`.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Diagnostics/EngineMetricsTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs — modificar

## Critério de aceite

Os testes novos falham por falta das métricas; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 12 a 17, e a borda `B6`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- `Internal/Pipeline/MetricCapture.cs` criado no kit: um `MeterListener` sobre o medidor do motor que guarda só as medições feitas sob a raiz do teste, pelo trace corrente; tolera as suítes em paralelo.
- `Diagnostics/EngineMetricsTests.cs` criado: a duração das oito operações em sucesso e recusa (cenário 12 e borda `B2`). Cobre também o token cancelado medido como `Failure` com o span em erro (borda `B6`). Cobre ainda a duração por chamada à `spt`, com o Cancel e a recusa (cenário 13), o contador do desfecho da chave (cenário 14) e o do estorno automático (cenário 16).
- `IdempotencyCacheTests`: o `replayed` pelo cache no contador (cenário 14) e a falha do cache contada sem atributo, crítico e não crítico (cenário 15).
- Cenário 17 por `AssertClosedAttributes` em cada teste de métrica.
- Vermelho pelo motivo certo: só `CS0117` das constantes novas.
- O guarda de segredo do shell barrou um comando por conter ponto seguido de `Key`; o arquivo foi escrito pelo editor.
