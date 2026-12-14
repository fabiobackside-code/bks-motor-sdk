---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-171: Validar a telemetria de ponta a ponta

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Validação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — release
**Agente:** validador
**Dependências:** TASK-170
**Status:** Concluída em 2026-12-14

---

## Contexto

Fecha a especificação de feature (FEAT): build sem cache, suíte inteira e cada critério de aceite conferido.

## Instrução

- `dotnet build --no-incremental` e `dotnet test` com o Docker no ar; colar as duas linhas.
- Conferir `CA-01` a `CA-21`, cada um com o teste ou a inspeção que o prova, numa tabela no Resultado.
- Conferir que os testes mudados são só os da regra 27.
- Rodar a API de exemplo com `AddBksEngineTelemetry` e um coletor local é da T-19; aqui não se sobe coletor.
- Marcar a FEAT, a especificação de teste e o índice como concluídos.

## Arquivos a criar ou modificar

- specs/features/FEAT-telemetria.md, specs/tests/TEST-telemetria.md, specs/tasks/INDEX-telemetria.md — modificar o Status

## Critério de aceite

Os 21 critérios implementados; build e suíte colados.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 19 e 21, e a conferência de todos
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- Build sem cache: `0 Aviso(s)` · `0 Erro(s)`.
- Suíte com o Docker no ar: `total: 1062` · `falhou: 0` · `concluído com êxito: 1062` · `ignorados: 0`.
- O coletor local com a API de exemplo fica para a T-19, como a instrução manda.

| Critério | Prova |
|---|---|
| `CA-01` | `TelemetryCompositionTests`: o mesmo trace e o recurso nos dois providers |
| `CA-02` | `TelemetryCompositionTests`: sem a chamada, nenhum provider |
| `CA-03` | `TelemetryCompositionTests`: as três recusas |
| `CA-04` | `TelemetryCompositionTests`: o `Tracing` e o `Metrics` do cliente no mesmo provider |
| `CA-05` | `DomainPurityTests` e `TransportBoundaryTests` verdes, com o SDK só em `Hosting/` |
| `CA-06` | `OperationSpanTests`: as oito operações em sucesso e recusa |
| `CA-07` | `DatabaseSpanTests`: o `CALL {spt}` com os atributos de banco e o do `Cancel`; a avaliação sem chave em `OperationSpanTests` |
| `CA-08` | `OperationSpanTests`: o `bks.transaction.read` sob as cinco operações |
| `CA-09` | `OperationSpanTests`: as constantes das etapas e a criticidade do `step.50` |
| `CA-10` | `OperationSpanTests`: o evento com `Success`, com `Failure` e ausente |
| `CA-11` | `SpanSecrecyTests`, e a senha no `SampleApiSqlTests` |
| `CA-12` | `EngineMetricsTests`: a duração das oito operações e o cancelamento |
| `CA-13` | `EngineMetricsTests`: a duração por chamada, o `Cancel` e a recusa |
| `CA-14` | `DatabaseSpanTests`, `EngineMetricsTests` e `IdempotencyCacheTests`: o desfecho no span e no contador |
| `CA-15` | `IdempotencyCacheTests`: a falha contada sem atributo, crítico e não crítico |
| `CA-16` | `EngineMetricsTests`: o contador com o código e o desfecho, e sem contagem quando não há desfazer |
| `CA-17` | `MetricCapture.AssertClosedAttributes` em cada teste de métrica |
| `CA-18` | `TelemetryNamesTests` |
| `CA-19` | as duas linhas acima e a conferência abaixo |
| `CA-20` | `ApprovedSurfaceTests`, `VocabularyTests`, `PackageBaselineTests` verdes; o README e o ARCHITECTURE lidos |
| `CA-21` | `MethodLengthTests` e `ExecutionPathTests` verdes |

- Testes que já existiam e mudaram a expectativa, todos da regra 27: `RecoveryTests`, `CloseUnknownTests`, `ReversalTests`, `SampleApiSqlTests` e `ExecutionTelemetryTests`, pelo nome e pelos atributos do span da `spt`.
- Mudanças em teste existente fora da regra 27, sem mudar expectativa: `IdempotencyCacheTests` ganhou asserções novas; `AutomaticReversalTests.CancelRefused` virou público para reúso; `GuardInventoryTests` passou a treze detectores, pela guarda nova da TASK-168.
- Nenhum teste esperava `bks.transaction.execute` numa operação que não fosse a execução, nem o número do desfecho da chave.
