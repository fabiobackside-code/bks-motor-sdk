---
relacionada: [ADR-020, ADR-022, ADR-039, ADR-048]
---
# Task — TASK-161: Compor a telemetria pelo motor

**Feature:** telemetria, `specs/features/FEAT-telemetria.md`
**Test Spec:** `specs/tests/TEST-telemetria.md`
**Índice:** `specs/tasks/INDEX-telemetria.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Build — composição
**Agente:** desenvolvedor
**Dependências:** TASK-160
**Status:** Concluída em 2026-12-14

---

## Contexto

Regras 1 a 7: a composição pelo motor, o recurso com o tenant e os dois pacotes aprovados pelo autor em 2026-12-13.

## Instrução

- Os pacotes `OpenTelemetry.Extensions.Hosting` e `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `1.19.1`, no `Bks.Engine.csproj`; `PACOTES.md` com as duas linhas, no papel da composição.
- `BksTelemetryOptions`, `sealed class` em `Bks.Engine.Hosting`, com `ServiceName`, `Tracing` e `Metrics`.
- `AddBksEngineTelemetry(this IServiceCollection, Action<BksTelemetryOptions>)`: recusa sem `AddBksEngine`, na segunda chamada e com `ServiceName` vazio; `AddOpenTelemetry` com o recurso `service.name` e `bks.tenant.id`, a fonte e o medidor do motor, o `Tracing` e o `Metrics` do cliente, o log e o `UseOtlpExporter`.
- Consultar a documentação atual do OpenTelemetry .NET antes de escrever a composição.
- Lista aprovada em `PublicApi/`, `VOCABULARIO.md`, e o README e o ARCHITECTURE do motor com a seção de composição, na mesma entrega, como pede a guarda de documentação.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Bks.Engine.csproj — modificar
- app/dotnet/src/Bks.Engine/Hosting/BksTelemetryOptions.cs — criar
- app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/ — modificar a lista aprovada
- docs/canonical/VOCABULARIO.md, PACOTES.md — modificar
- app/dotnet/README.md, app/dotnet/ARCHITECTURE.md — modificar

## Critério de aceite

Os testes da TASK-160 passam; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 1 a 5, e as bordas `B1` e `B5`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos pela regra 27
- [x] Nenhum pacote NuGet além dos dois aprovados para a TASK-161
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- build: `dotnet build --no-incremental` com `0 Aviso(s) · 0 Erro(s)`.
- testes: `total: 998 · falhou: 0 · concluído com êxito: 998 · ignorados: 0`.
- `OpenTelemetry.Extensions.Hosting` e `OpenTelemetry.Exporter.OpenTelemetryProtocol` 1.19.1 no `Bks.Engine.csproj`; o `PACOTES.md` já os listava.
- `BksTelemetryOptions`, com construtor explícito documentado, e `AddBksEngineTelemetry`, que registra as options no contêiner e recusa a segunda chamada por elas.
- Lista aprovada, `VOCABULARIO.md`, README e ARCHITECTURE atualizados na mesma entrega.
