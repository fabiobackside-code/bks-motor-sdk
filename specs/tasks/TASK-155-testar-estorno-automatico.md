---
relacionada: [ADR-026, ADR-030, ADR-042]
---
# Task — TASK-155: Testar o estorno automático e a decisão pelo pós-processamento

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — pipeline
**Agente:** testador
**Dependências:** TASK-154
**Status:** Pendente

---

## Contexto

O crítico que falha com o executor em sucesso desfaz a confirmada pelo `Cancel` com `Confirmed`, ou cancela a pendente com `Executed`. O crítico do pendente pode decidir a pendente uma vez. Regras 17 a 32.

## Instrução

- No `ExecuteAsync`: resposta com o erro do pós e `50205`, linha `C` com marca e sem referência, recuperação `Reversed`; repetir com o pós que lança.
- O reenvio da chave devolve os dois erros, sem `spt` e sem pós; a trilha termina com o passo `Cancel` e `50205`; o `info_cancel` guarda os dois erros.
- A `spt` recebe `Confirmed` e `Reversed`, e o ramo `Confirmed` roda; no pagamento, o saldo volta.
- Nas decisões: a confirmação desfeita como no `ExecuteAsync`; o cancelamento devolve `60705` seguido do erro do pós, sem outra `spt`.
- No pendente: o crítico que falha cancela a pendente com `Executed`; no estorno, o desfazer devolve a original a `Confirmed` e aceita novo estorno; o desfazer que falha acrescenta `50204` e leva a `CompensationFailed`.
- A decisão pelo `decision`: confirma e cancela a pendente; recusa com `40014` no modo completo, com o executor em falha e na segunda chamada; decidir e depois falhar leva ao estorno automático.
- O cancelamento do token durante o crítico, depois da confirmação, desfaz com token vivo e repassa a exceção; o código sem log desfaz sem o bit de registro.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/AutomaticReversalTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PostProcessingDecisionTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs — modificar

## Critério de aceite

Os testes novos falham por falta do comportamento; os demais seguem verdes.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 8 a 14 e 16 a 18, e as bordas `B4`, `B5` e `B6`
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
