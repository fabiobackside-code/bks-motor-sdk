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
**Status:** Concluída em 2026-12-02, na quarta tentativa do LOOP-4:
- tentativa 1: `CS0019`, o `??` entre `BksResult<TOut>` e `BksResult<bool>` no fechamento do span;
- tentativa 2: `CS0411`, o tipo do `Proceed` não inferido;
- tentativa 3: suíte com uma falha, a guarda nova pegava o `Catalog.ReadAsync`; a guarda passou a procurar
  `Keys.ReadAsync(` e `Keys.RequestAsync(`;
- tentativa 4: verde.

A etapa `[20]` é o `IdempotencyStep`, que o `ExecutionPorts` carrega no lugar da porta da chave; o
`KeyReplay` monta o sucesso e o erro gravados. A guarda do cenário 22 está em `ExecutionPathTests`. O
caminho até o runner não mudou, porque a etapa roda antes do executor e não aninhada; a tabela de saltos
do `ARCHITECTURE.md` segue a mesma, e o teste de saltos passa sem mudança. A fábrica do `40010` entrou no
`BksErrorCodesTests`. Build com `0 Aviso(s) · 0 Erro(s)`; testes com `total: 684 · falhou: 0 · concluído com
êxito: 684 · ignorados: 0`.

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 1 a 8, 10, 22
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
