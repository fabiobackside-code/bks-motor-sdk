---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-107: Criar os tipos do cache, o registro e as constantes

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Create — porta e registro
**Agente:** implementador
**Dependências:** TASK-106
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4. Criados `IBksIdempotencyCache`,
`BksIdempotencyLookup` e `BksIdempotencyEntry`; o registro guarda o cache como singleton e a criticidade
num `IdempotencyCacheRegistration` interno; o segundo registro lança `BksCompositionException`. As
constantes `ExecutionInProgress` e `CriticalIdempotencyCacheFailed` e os cinco nomes de telemetria entraram;
o `VOCABULARIO.md` marca o cache como entregue. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 663 · falhou: 0 · concluído com êxito: 663 · ignorados: 0`.

---

## Contexto

Os tipos públicos do cache passam a existir, sem uso ainda na etapa da chave. Regras 16 a 20, 30, 33 da especificação de feature.

## Instrução

- `IBksIdempotencyCache`, `BksIdempotencyLookup` e `BksIdempotencyEntry` em `Bks.Engine.Extensibility`, com documentação XML.
- `AddBksIdempotencyCache<TCache>(bool critical = false)` em `BksEngineServiceCollectionExtensions`, guardando o tipo e a criticidade; o segundo registro lança `BksCompositionException`.
- As constantes `ExecutionInProgress` e `CriticalIdempotencyCacheFailed` em `BksErrorCodes`, e os nomes `bks.idempotency.cache.outcome`, `bks.idempotency.replay`, `hit`, `miss` e `failed` em `BksDiagnostics`.
- `VOCABULARIO.md`: o cache passa a entregue, com os tipos novos.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Extensibility/IBksIdempotencyCache.cs — criar
- app/dotnet/src/Bks.Engine/Extensibility/BksIdempotencyLookup.cs — criar
- app/dotnet/src/Bks.Engine/Extensibility/BksIdempotencyEntry.cs — criar
- app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Results/BksErrorCodes.cs — modificar
- app/dotnet/src/Bks.Engine/Diagnostics/BksDiagnostics.cs — modificar
- docs/canonical/VOCABULARIO.md — modificar

## Critério de aceite

Os cenários 18, 19, 24, 25 e 27 passam; a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 18, 19, 24, 25, 27
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
