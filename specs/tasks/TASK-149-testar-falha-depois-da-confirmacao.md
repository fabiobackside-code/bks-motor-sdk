---
relacionada: [ADR-029, ADR-039]
---
# Task — TASK-149: Testar a falha depois da confirmação e do cancelamento

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — executor
**Agente:** testador
**Dependências:** TASK-148
**Status:** Pendente

---

## Contexto

Hoje a falha devolvida pelo `ConfirmAsync` depois de a `spt` confirmar leva a um `Cancel` sobre a confirmada, e a exceção nesse ponto escapa. A regra pede sucesso com a falha no span. Regras 39 a 41.

## Instrução

- Executor de teste cujo `ConfirmAsync` chama a `spt` e então devolve falha, lança ou é cancelado: resposta de sucesso com a saída da `spt` e o NSU (número sequencial único), sem `Cancel`, chave concluída com sucesso e span da ação marcado.
- Executor cujo `CancelAsync` chama a `spt` e então devolve falha ou lança: a resposta é a falha que motivou a compensação, sem o erro do corpo nem `50204`.
- Reescrever os testes de compensação que esperam o `Cancel` depois do `Confirm` (regra 52).

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/AfterSptEffectTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/CompensationTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/ExecutorTestKit.cs — modificar

## Critério de aceite

Os testes novos e os reescritos falham pelo comportamento atual; os demais seguem verdes.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 23 e 24
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
