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
**Status:** Concluída em 2026-12-11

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 23 e 24
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na primeira tentativa. Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte em
`total: 938 · falhou: 5 · concluído com êxito: 933 · ignorados: 0`. Os 5 vermelhos são os casos de
`AfterSptEffectTests`, todos pelo comportamento atual:

- depois da `spt` do `Confirm`, a falha devolvida dá `62906` e `50204`, porque o motor manda o `Cancel` sobre a
  confirmada; a exceção dá `50002` e `60999`; o token cancelado escapa como `OperationCanceledException`;
- depois da `spt` do `Cancel`, a falha e a exceção somam `50204` à causa `62903`.

Os testes rodam contra o banco, com cinco códigos de teste sobre a `spt` da nota, e conferem a saída da `spt` com
o NSU, a ausência de `Cancel`, a linha `C` sem marca, a chave concluída com sucesso e o span da etapa 40 marcado
em erro, do mesmo trace do teste.

Desvios: o `CompensationTests.cs` e o `ExecutorTestKit.cs` não mudaram. Nenhum teste de compensação espera o
`Cancel` depois de a `spt` confirmar: a recusa do `Confirm` que eles cobrem vem da própria `spt`, e o caso que
lança depois do `Confirm`, em `UncertainOutcomeTests`, já confere que não há `Cancel`. Os executores dos casos
novos ficaram dentro do próprio arquivo de teste.

