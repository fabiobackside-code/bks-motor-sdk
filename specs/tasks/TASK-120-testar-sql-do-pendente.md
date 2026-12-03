---
relacionada: [ADR-042, ADR-049, ADR-053]
---
# Task — TASK-120: Testar as rotinas SQL do pendente e a recusa da etapa 1

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — SQL
**Agente:** testador
**Dependências:** TASK-119
**Status:** Pendente

---

## Contexto

A chave em 4 guarda os dados brutos, a recuperação devolve o que a decisão precisa, e a etapa 1 que não acha a linha recusa. Regras 9, 31, 33 e 34.

## Instrução

- `bks.spx_idempotency` com estado 4 grava `transaction_id` e `raw_data`; de 4 para 2 troca o `raw_data`.
- `bks.spx_recover_transaction` devolve a entrada do `Execute` e as saídas do `Confirm` e do `Cancel`, e não grava.
- O template e as duas `spt` de exemplo devolvem `p_status` `60701` e `p_error` `Business` na etapa 1 do `Confirm` e do `Cancel` que não acha a linha.
- Reescrever os testes do esquema SQL que conferem os parâmetros antigos da recuperação.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Sql/IdempotencyRoutineTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/RecoveryTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SptTemplateTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SqlRoutines.cs — modificar

## Critério de aceite

Os testes novos falham pela ausência do comportamento; os demais seguem verdes.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 20, 21
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto, e os reescritos pela regra 39
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
