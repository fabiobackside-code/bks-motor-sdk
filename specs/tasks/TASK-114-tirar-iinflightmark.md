---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-114: Tirar a IInFlightMark

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Refatoração
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Simplify — marca da sessão
**Agente:** implementador
**Dependências:** TASK-113
**Status:** Concluída em 2026-12-03, tentativa 1 do LOOP-4. O teste `InFlightMark_HasNoInterface`
falhou antes e passa depois. A `IInFlightMark` saiu, e o `CompleteExecution` recebe a `BksSession`. O uso
concorrente com `40009` roda sem mudança. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 709 · falhou: 0`.

---

## Contexto

A interface tem uma implementação e nenhum dublê; a chave em andamento não lhe deu segundo uso. Regras 28 da especificação de feature.

## Instrução

- Teste de arquitetura: o tipo `IInFlightMark` não existe no assembly.
- O `CompleteExecution` recebe a marca da sessão sem interface.
- O cenário 15 da especificação de teste da execução, uso concorrente com `40009`, roda sem mudança.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Internal/Pipeline/IInFlightMark.cs — remover
- app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Architecture/InternalShapeTests.cs — modificar

## Critério de aceite

O teste novo passa e a suíte inteira fica verde, antes e depois da mudança.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 23
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
