---
relacionada: [ADR-030, ADR-049, ADR-053]
---
# Task — TASK-147: Testar o cancelamento pelo estado esperado, a chave e os dois ramos do template

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — esquema SQL
**Agente:** testador
**Dependências:** TASK-146
**Status:** Pendente

---

## Contexto

O estorno automático pede três mudanças no SQL: a etapa 1 do `Cancel` pelo estado esperado, a conclusão explícita da chave já concluída com sucesso e o ramo `Confirmed` no bloco `Cancel` do template. Regras 21 a 28.

## Instrução

- A tabela do cenário 15 sobre a etapa 1 do `Cancel` da `bks.spx_log_transaction`, com `p_expected_status` `Executed`, nulo, `Confirmed` e um valor inválido, que lança `22023`.
- A etapa 2 do `Cancel` sobre a confirmada grava em `info_cancel` e mantém o `completed_at` da confirmação.
- A `bks.spx_idempotency` segue lançando `22023` ao gravar em chave concluída; com o pedido explícito, só a chave concluída com sucesso passa a erro, e a trilha ganha o passo `Cancel` com o código do erro. A chave concluída com erro lança `22023` mesmo com o pedido.
- A chave e o `info_cancel` guardam dois erros, o do pós-processamento e o `50205`, e a leitura da chave os devolve na ordem.
- A `spt` do template recebe `p_expected_status` e o repassa à etapa 1; com `Confirmed`, roda o ramo da confirmada. A `spt_sample_note` e a `spt_sample_note_reversal` têm os dois ramos; a de estorno, no ramo `Confirmed`, tira a marca da original.
- A `spt_payment` do exemplo: o ramo `Executed` libera a reserva, e o `Confirmed` devolve o valor debitado.
- Reescrever os testes que fixam a assinatura antiga da etapa 1 do `Cancel` e da `bks.spx_idempotency` (regra 52).

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Sql/LogRoutineTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/IdempotencyRoutineTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SptTemplateTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SampleNoteTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SampleReversalTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SamplePaymentTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SqlRoutines.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/InstallationTests.cs — modificar

## Critério de aceite

Os testes novos e os reescritos falham pelo SQL atual; os demais seguem verdes.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 15, 28 e 10, na parte do SQL
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
