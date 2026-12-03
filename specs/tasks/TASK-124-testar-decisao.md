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
**Dependências:** TASK-129
**Status:** Concluída em 2026-12-03, com os vermelhos previstos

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 8 a 19, 22; `E1` a `E3`, `E5`, `E6`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

43 testes novos, dos quais 42 vermelhos pela ausência das rotas. As decisões são chamadas por reflexão em
`DecisionTestKit`, para a suíte compilar antes de `ConfirmPendingAsync` e `CancelPendingAsync` existirem.
O teste do caminho do `ExecutePendingAsync` já fica verde.

| Arquivo | Cobre |
|---|---|
| `DecisionTests.cs` | cenários 4 (decisões), 6b, 8 a 16; bordas `E1` a `E6` |
| `RehydrationTests.cs` | cenários 17 a 19 |
| `ExecutionPathTests.cs` | cenário 22: três rotas, até sete saltos, e o tipo `Decision*` em `Internal/Pipeline/` |
| `EndToEndTestKit.cs` | `DecisionProbe`, os códigos `TEST.NOTE.REHYDRATE`, `TEST.NOTE.CREATE` e `TEST.CONFIRM.CANCELS`, o `BeforeSpt` e o tenant por motor |

Desvios da instrução:

- **Recusa do `Confirm`:** o cenário 14 usa a `spt_test_confirm_refuses` que já existia, que recusa com
  `62904`, e não uma nova com `62914`. O `AdapterTestKit` não mudou.
- **Órfão da borda `E1`:** o cancelamento da chamada depois do `Execute`, no modo completo, compensa. O
  teste desfaz a compensação à mão no log e na chave para ter a transação em `P` com a chave em 1.
- **Nome do campo no `60700`:** a FEAT não fixava o texto; o teste pede o nome da propriedade do cabeçalho.
  Passado à TASK-125.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 784 · falhou: 42`, todos com `IBksSession não tem ConfirmPendingAsync`,
  `IBksSession não tem CancelPendingAsync` ou, no tipo da decisão, `Assert.NotEmpty() Failure`
