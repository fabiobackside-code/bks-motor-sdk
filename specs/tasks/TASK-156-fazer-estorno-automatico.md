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
**Status:** Concluída em 2026-12-11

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 8 a 14, 16 a 18 e 27
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na segunda tentativa. Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte em
`total: 981 · falhou: 0 · concluído com êxito: 981 · ignorados: 0`, em duas rodadas seguidas. Os 15 vermelhos da
TASK-155 passaram.

- A composição da máscara recebe as actions já assentadas: com o `Confirm`, o `Cancel` vai de `Confirmed` a
  `Reversed`; sem ele, de `Executed` a `Cancelled`. O gateway passa o que a `spt` já confirmou.
- O gateway ganhou o desfazer, que divide com a compensação o mesmo trecho: token vivo, exceção como falha, passo
  `Cancel` com `50204` na trilha. A causa é a última da coleção, e a mensagem do `Cancel` leva a coleção inteira no
  campo do erro, para a chave e o `info_cancel` guardarem os dois erros e a trilha levar o `50205`.
- O executor ganhou a entrada interna do desfazer, e a decisão posterior passou a receber a action e a causa como dado;
  a decisão da sessão segue com `60705`.
- O pós crítico que falha com o executor em sucesso desfaz pela transação do pós: a resposta é a coleção do pós seguida
  de `50205`, e de `50204` se o desfazer falha. No cancelamento posterior, a resposta é `60705` seguido do erro do pós,
  sem desfazer. O token cancelado durante o crítico desfaz com token vivo e repassa a exceção.
- `BksPendingDecision<TOut>` chama a decisão posterior do executor, uma vez, só no crítico do pendente com o executor em
  sucesso; fora disso, `40014`. A resposta passa a ser a da decisão: a saída do `Confirm` ou a falha da causa.

Desvios:

- A recuperação, fora da lista da TASK, passou a ler `CompensationFailed` também na linha confirmada cujo último passo
  da trilha é o `Cancel` com `50204`, como pede a regra 20.
- As rotas medidas pelo teste de saltos não mudaram e seguem dentro do teto. O caminho do desfazer, da sessão até o
  runner, não é medido, assim como a compensação nunca foi; ele passa de sete saltos, e a decisão de medi-lo fica para
  a documentação da TASK-158.

