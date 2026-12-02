---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-111: Extrair a etapa da chave e fazer o reenvio pelo banco

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — etapa da chave
**Agente:** implementador
**Dependências:** TASK-110
**Status:** Pendente

---

## Contexto

A etapa da chave sai do `CompleteExecution` e passa a montar o reenvio. Regras 5 a 15, 27, 39 da especificação de feature.

## Instrução

- Tipo interno próprio em `Internal/Pipeline/`, com o span da etapa, a leitura completa, o pedido do estado 1 e o reenvio.
- Sucesso: desserializa os dados brutos no `TOut` com as opções do motor, sem conferir o `output_schema`; falha de desserialização vira `50106`. `TransactionId` da chave.
- Erro: recompõe o `BksError` com a origem gravada, ou `Engine` sem ela; o reportável segue a regra da primeira chamada.
- `40010` para estado 1 e 4; `40008` para a corrida e para o código diferente.
- Atributo `bks.idempotency.replay` no reenvio.
- Tabela de saltos do `ARCHITECTURE.md` e o `ExecutionPathTests` atualizados, com sete saltos ou menos.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Internal/Pipeline/IdempotencyStep.cs — criar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionErrors.cs — modificar
- app/dotnet/ARCHITECTURE.md — modificar, a tabela de saltos
- app/dotnet/tests/Bks.Engine.Tests/Architecture/ExecutionPathTests.cs — modificar, se a tabela mudar

## Critério de aceite

Os cenários 1 a 8, 10 e 22 passam; a suíte inteira fica verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 1 a 8, 10, 22
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
