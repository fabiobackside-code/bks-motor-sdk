---
relacionada: [ADR-003, ADR-026, ADR-049, ADR-054]
---
# Task — TASK-140: Fazer o estorno no núcleo de execução

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — estorno
**Agente:** implementador
**Dependências:** TASK-139
**Status:** Pendente

---

## Contexto

Os cenários da TASK-139. O estorno passa pelo `CompleteExecution` com o modo `Reverse`, e a conferência
da original vem antes da etapa da chave. Regras 25 a 36.

## Instrução

- A composição recusa a ligação para código não registrado, para outro estorno e para si mesmo, com
  `BksCompositionException` nomeando o código.
- `IBksSession.ReverseAsync<TIn, TOut>(code, original, input, idempotencyKey, ct)`, pela ordem da regra 28.
- `40013` no `ExecuteAsync` e no `ExecutePendingAsync` de código de estorno, e no `ReverseAsync` de código
  sem ligação. `40012` quando o código do `BksTransactionKey` difere do ligado, antes de ler o log.
- A conferência da original usa a leitura da recuperação e devolve `60600` a `60603` com origem `Engine`.
- O contexto leva o modo `Reverse` e o `ReversalOf`; o `p_context` ganha `reversal_of` ao lado do modo da
  regra.
- O reenvio da chave do estorno devolve a primeira resposta antes da conferência, pela etapa da chave.
- O caminho tem sete saltos ou menos; a tabela de saltos acompanha.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/IBksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ExecutionRequest.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionGateway.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionErrors.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Contract/TransactionRegistry.cs — modificar
- app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt — modificar
- app/dotnet/ARCHITECTURE.md — a tabela de saltos

## Critério de aceite

Os testes da TASK-139 passam; a suíte inteira fica verde, e o teste de saltos confere as quatro rotas.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 14 a 20, 22
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
