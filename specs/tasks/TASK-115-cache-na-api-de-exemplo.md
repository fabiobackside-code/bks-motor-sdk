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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 26
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
