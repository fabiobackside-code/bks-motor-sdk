# Task — TASK-040: Alinhar os nomes da telemetria da sessão ao NQuantic

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [TXC]
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-039
**Decisão:** ADR-048
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — vermelho antes: `CS0117` em `BksDiagnostics.SessionOpenSpanName`; depois `0 Aviso(s)`, `0 Erro(s)`, `total: 189 · falhou: 0 · ignorados: 0`; 11 constantes novas na lista aprovada

---

## Contexto

O ADR-048 alinha a telemetria da sessão ao motor NQuantic 3.x: os nomes de span, de instrumento e de atributo são constantes públicas de `BksDiagnostics`; o evento de erro usa `error.type`; o desfecho da métrica é `Success` ou `Failure`.

## Instrução

Mudar primeiro os testes de `SessionTelemetryTests` para os valores novos e vê-los falhar; depois mover os nomes de `SessionTelemetry` para constantes públicas de `BksDiagnostics`, usadas pelos testes, e atualizar a lista aprovada.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Diagnostics/SessionTelemetryTests.cs` — modificar
- `app/dotnet/src/Bks.Engine/Diagnostics/BksDiagnostics.cs` — modificar
- `app/dotnet/src/Bks.Engine/Internal/Session/SessionTelemetry.cs` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` — modificar

## Critério de aceite

Os testes de telemetria passam com `error.type` no evento e `Success`/`Failure` no desfecho, e os nomes vêm das constantes de `BksDiagnostics`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes passando: Cenários 18 e 19, emendados
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
