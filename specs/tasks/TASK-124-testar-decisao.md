---
relacionada: [ADR-019, ADR-023, ADR-039, ADR-042]
---
# Task — TASK-124: Testar as duas decisões, a aceitação e a reidratação

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — decisão
**Agente:** testador
**Dependências:** TASK-123
**Status:** Pendente

---

## Contexto

`ConfirmPendingAsync` e `CancelPendingAsync`: leitura do log, cabeçalho, tabela de aceitação, reidratação, gateway. Regras 11 a 31.

## Instrução

- Cenários 8 a 19, 22 e as bordas `E1` a `E3`, `E5` e `E6`.
- O kit de teste ganha a nota cuja `spt` recusa o `Confirm` com `62914` e a nota com `rehydrate` programável.
- O teste de saltos ganha as três rotas novas.
- Vindos da TASK-122: as linhas `ConfirmPendingAsync` e `CancelPendingAsync` do cenário 4 (`40011` na
  `SAMPLE.NOTE.READ`), o caso b do cenário 6 (chave em 1 por falha na gravação do estado 4, e a
  confirmação pela mesma sessão aceita) e a borda `E4`. Use o gatilho do banco de
  `PendingModeTests.RefuseTheAwaitingKeyAsync`.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/DecisionTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/RehydrationTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Database/PostgreSql/AdapterTestKit.cs — modificar
- o teste de saltos — modificar

## Critério de aceite

Os testes novos falham pela ausência das rotas; os demais seguem verdes.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 8 a 19, 22; `E1` a `E3`, `E5`, `E6`
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
