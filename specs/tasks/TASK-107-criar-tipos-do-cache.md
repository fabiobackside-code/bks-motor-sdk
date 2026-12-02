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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 18, 19, 24, 25, 27
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
