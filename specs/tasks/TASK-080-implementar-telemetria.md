---
relacionada: [ADR-025, ADR-048, ADR-053, ADR-054]
---
# Task — TASK-080: Implementar a telemetria da execução

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-079
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4. Build com `0 Aviso(s) · 0 Erro(s)`;
testes com `total: 448 · falhou: 0 · ignorados: 0`. A base interna de etapa é o `PipelineStep`, em
`Internal/Pipeline/`: abre o span, roda a etapa e o marca em erro na falha ou na exceção. Ela abre o
`step.20`, o `step.40` e o `bks.catalog.resolve`. O `bks.idempotency.check` abre dentro do `step.20`, e o
`bks.spt.exec`, no `ActionGateway`, no ponto em que a chamada chega ao runner.

---

## Contexto

Os testes da TASK-079 estão vermelhos. Entram os spans internos da regra 68 da FEAT (especificação de
feature), pela base interna de etapa para `step.20` e `step.40`. O código que executa transação usa só a
API de tracing de `System.Diagnostics`.

## Instrução

- As constantes novas em `BksDiagnostics`, com documentação XML.
- `step.20` e `step.40` abertos pela base interna de etapa. `step.20` só existe quando a `[20]` roda, no
  código com `uses_idempotency`.
- `bks.catalog.resolve` na leitura do catálogo; `bks.idempotency.check` na consulta e no registro da
  chave, só com a idempotência ligada; `bks.spt.exec` em cada chamada de `spt`, a do `Cancel` inclusive.
- Falha marca o span em erro. Payload, saída e senha não entram em atributo nem em evento.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Diagnostics/BksDiagnostics.cs` — modificar
- `app/dotnet/src/Bks.Engine/Internal/Pipeline/` — modificar: a base interna de etapa e os spans
- `app/dotnet/README.md` — modificar: o que o trace de uma transação mostra, com e sem idempotência
- `app/dotnet/ARCHITECTURE.md` — modificar: os spans da execução

## Critério de aceite

Os testes da TASK-079 passam. A suíte inteira segue verde, com `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes passando: 50
- [x] Sem regressões nos testes existentes
- [x] `PublicApi/Bks.Engine.publicapi.txt` bate com o código
- [x] README.md e ARCHITECTURE.md atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] `writing_guard` sem achado no `README.md` e no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
