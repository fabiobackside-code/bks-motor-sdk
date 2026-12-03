---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-115: Pôr o cache em memória na API de exemplo

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Create — exemplo
**Agente:** implementador
**Dependências:** TASK-113
**Status:** Concluída em 2026-12-03, tentativa 1 do LOOP-4. O `InMemoryIdempotencyCache`, com o
registro `AddSampleIdempotencyCache` lido de `Sample:IdempotencyCache:Enabled`, desligado no
`appsettings.json`. O endpoint aquece pelo `WarmFrom` depois do `ExecuteAsync`, e o aquecimento grava só o
sucesso, anotado na regra 35 da FEAT e no `ARCHITECTURE.md`. O `.http` ganhou o reenvio de aluno e de
médico com chave fixa, e o README do exemplo, a seção do cache. O `SampleApiCacheTests` cobre o cenário
26. Build com `0 Aviso(s) · 0 Erro(s)`; testes com `total: 711 · falhou: 0`.

---

## Contexto

A API de exemplo mostra o cache do consumidor e quem o aquece. Regras 34 a 36 da especificação de feature.

## Instrução

- `InMemoryIdempotencyCache` no exemplo, registrado só com `Sample:IdempotencyCache:Enabled` verdadeiro.
- O endpoint das transações com chave aquece o cache depois do `ExecuteAsync`, com o desfecho final recebido.
- `.http` com o reenvio de cadastrar aluno e de cadastrar médico; README do exemplo com como ligar o cache.
- **Cenário 26** na suíte do motor, que já referencia o exemplo.

## Arquivos a criar ou modificar

- app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/InMemoryIdempotencyCache.cs — criar
- app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/TransactionEndpoints.cs — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/Program.cs — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/appsettings.json — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/Bks.Engine.Sample.Api.http — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/README.md — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApiCacheTests.cs — criar

## Critério de aceite

O cenário 26 passa; a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 26
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
