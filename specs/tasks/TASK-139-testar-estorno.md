---
relacionada: [ADR-003, ADR-026, ADR-049, ADR-054]
---
# Task — TASK-139: Testar o estorno e a ligação

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — estorno
**Agente:** testador
**Dependências:** TASK-138
**Status:** Concluída em 2026-12-07, na primeira tentativa do LOOP-4

---

## Contexto

O estorno confere a original antes da `spt`, entrega o NSU (número sequencial único) dela pelo contexto e reusa a marca e o
desfazer do esquema SQL. Regras 25 a 35 da especificação de feature.

## Instrução

- O kit de teste ganha `SAMPLE.NOTE.REVERSAL` no catálogo, sobre a `spt_sample_note_reversal`, e um
  código de estorno ligado a `SAMPLE.NOTE.NOKEY`.
- Escrever os cenários 14 a 20 e as bordas `E5` e `E6` contra `ReverseAsync`, que ainda não existe: o
  vermelho previsto é o de compilação, isolado no arquivo novo.
- O cenário 17 fica nos testes de composição, sem banco.
- O cenário 20 usa um gatilho só do teste, ligado entre a leitura da original e a chamada da `spt`, que
  marca a original como estornada.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/ReversalTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Hosting/AddBksTransactionTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs — modificar

## Critério de aceite

Os testes novos falham só por compilação ou pelo comportamento ausente; o resto da suíte segue verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 14 a 20; `E5`, `E6`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

21 testes novos, dos quais 20 vermelhos: a rota `ReverseAsync` ainda não existe, e a composição ainda não recusa a
ligação. A rota é chamada por reflexão em `ReversalTests`, para a suíte compilar antes de o método existir.

| Arquivo | Cobre |
|---|---|
| `ReversalTests.cs` | cenários 14 a 16, 18 a 20; bordas `E2`, `E5` e `E6` |
| `AddBksTransactionTests.cs` | cenário 17: os três registros recusados e o caso b, que já passa no verde |

Desvios da instrução:

- **`PipelineTestKit.cs`:** não mudou. O catálogo e o registro do estorno já estavam em `RecoveryTestKit`, e o
  executor que falha e o que lança ficaram no próprio `ReversalTests`.
- **Cenário 20:** o gatilho é o `CallLog.BeforeSpt` do kit, que marca a original antes da `spt` do `Execute`.
- **Cenário 15, `60601`:** a linha de estorno com o código `SAMPLE.NOTE` vem do `ReverseByHandAsync`. Um estorno
  gravado pelo motor leva o código de estorno, e a conferência o recusaria antes, com `60600`.
- **`E2`:** estornar o próprio estorno com o código de estorno informa um `BksTransactionKey` de outro código que o
  ligado. O teste aceita `40012` ou `40013`, e o resultado real fica no Status da TASK-140.
- **Cenário 22:** a rota do `ReverseAsync` entra no `ExecutionPathTests` na TASK-140.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 888 · falhou: 20 · concluído com êxito: 868 · ignorados: 0`, as 20 falhas pela rota e pela
  ligação ainda ausentes
