---
relacionada: [ADR-026, ADR-030, ADR-042]
---
# Task — TASK-156: Fazer o estorno automático e a decisão pelo pós-processamento

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — pipeline
**Agente:** implementador
**Dependências:** TASK-155
**Status:** Pendente

---

## Contexto

O desfazer passa pelo mesmo caminho da compensação, no gateway das actions, com o estado esperado como dado da chamada. A decisão pelo pós reusa a decisão posterior. Regras 17 a 32, 46 e 47.

## Instrução

- A forma da action `Cancel` passa a levar o estado esperado e o alvo: `Executed` e `Cancelled` no cancelamento comum, `Confirmed` e `Reversed` no desfazer da confirmada.
- Com o crítico em falha e o executor em sucesso, o motor chama o `CancelAsync` do executor com a causa `50205` e o estado conforme a transação esteja confirmada ou pendente; a resposta é a coleção do pós seguida de `50205`, e de `50204` se o desfazer falha, com o passo de compensação que falhou na trilha.
- A chave é reconcluída em erro pelo pedido explícito da TASK-148, com os dois erros.
- `BksPendingDecision<TOut>` chama o `ConfirmAsync` ou o `CancelAsync` do executor, uma vez, só no crítico do pendente com o executor em sucesso; fora disso, `40014`. A resposta passa a ser a da decisão.
- O teste de saltos e a tabela de saltos do `ARCHITECTURE.md` passam a ter todas as rotas com sete saltos ou menos.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Internal/Domain/ActionMask.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionGateway.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ — o tipo interno do pós-processamento
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksPendingDecision.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionErrors.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Architecture/ExecutionPathTests.cs — modificar

## Critério de aceite

Os testes da TASK-155 e o teste de saltos passam; a suíte inteira fica verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 8 a 14, 16 a 18 e 27
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
