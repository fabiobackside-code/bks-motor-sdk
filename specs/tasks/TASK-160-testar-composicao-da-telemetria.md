---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-160: Testar a composição da telemetria

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — composição
**Agente:** testador
**Dependências:** nenhuma
**Status:** Concluída em 2026-12-14

---

## Contexto

O cliente compõe a telemetria pelo motor com `AddBksEngineTelemetry`, que ainda não existe. Regras 1 a 7.

## Instrução

- Compilar contra a superfície nova pede os tipos: os testes que os usam entram com a TASK-161, como na 4d; aqui ficam os que já compilam, com a recusa e o contêiner sem a chamada.
- O processador de teste, uma `BaseProcessor<Activity>` do próprio teste, guarda os spans exportados e lê o recurso do provider; a fonte e o medidor `Cliente.Teste`.
- Cenários 1 a 4: o mesmo trace, o recurso com `service.name` e `bks.tenant.id`, nenhum provider sem a chamada, as três recusas com `BksCompositionException` e o `Tracing` e o `Metrics` do cliente no mesmo provider.
- Cenário 5: a guarda de pureza confere o SDK e o exportador só em `Bks.Engine.Hosting`; a baseline de pacotes espera os dois pacotes novos.
- Bordas `B1`, o exportador sem coletor não muda o resultado, e `B5`, o `ServiceName` com espaços nas pontas.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Hosting/TelemetryCompositionTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Hosting/TelemetryTestKit.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Architecture/PackageBaselineTests.cs — modificar, se a baseline viver no teste

## Critério de aceite

Os testes novos falham por falta da composição, ou não compilam até a TASK-161; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 1 a 5, e as bordas `B1` e `B5`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- vermelho pelo motivo certo: o build parou em `CS0234` e `CS0246`, sem o SDK do OpenTelemetry e sem `AddBksEngineTelemetry`.
- dez testes em `Hosting/TelemetryCompositionTests.cs`: o mesmo trace e o recurso, nenhum provider sem a chamada, as três recusas, o `ServiceName` com espaços, o `Tracing` e o `Metrics` do cliente, o exportador sem coletor e os dois pacotes no projeto.
- Desvio: o processador e o exportador de métricas ficaram dentro do arquivo de teste, sem `TelemetryTestKit.cs`. A transação de teste é a nota sem log e sem idempotência, porque o runner falso não devolve NSU (número sequencial único). A guarda de pureza e a baseline de pacotes já cobriam o cenário 5 e não mudaram.
