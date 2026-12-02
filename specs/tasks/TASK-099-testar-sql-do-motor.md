---
relacionada: [ADR-016, ADR-052, ADR-060]
---
# Task — TASK-099: Testar o SQL do motor

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-088
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4. Antes dos testes novos, o
`LogRoutineTests` e o `IdempotencyRoutineTests` rodaram verdes, na suíte de `total: 589 · falhou: 0`: são a
regressão da TASK-100. Criados `SampleNoteReadTests`, para a 930, e `RoutineShapeTests`, que lê o corpo das
`spx` no `pg_proc`; o `SampleReversalTests` ganhou os casos da 920; o `SptTemplateTests` passou a conferir o
template, a 910, a 920 e a 930; o `CommentBudgetDetector` ganhou o `InspectSql`, com prefixo `--`, e o
`CommentBudgetTests`, os três testes sobre `app/sql/postgresql/`. O código de erro dos casos é `62905`, e
não o `62205` da tabela do cenário 95, porque a faixa `622xx` é da API de exemplo e a guarda da TASK-088
recusa o número na suíte. O `50500` é provocado por um `Confirm` com chave ausente, que faz a
`spx_idempotency` falhar com `22023`. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 614 · falhou: 14 · ignorados: 0`, todos previstos:
- cenário 95: o `Cancel` com erro no payload, na 920 e na 930, conclui a chave com `60999`; os casos sem
  erro já passam; as duas `spx` comparam estado e ação por literal (`p_status IN (2, 3)`,
  `v_transition NOT IN (2, 4, 8)`); a `spx_idempotency` relê a chave numa subconsulta; a
  `spx_log_transaction` não tem os blocos marcados por transição e escreve o `v_key_rows` sem lê-lo;
- cenário 96: o `p_error` do `50500` não tem `routine`; os quatro scripts não leem o `PG_EXCEPTION_CONTEXT`;
  a 920 e a 930 não passam o `p_payload -> 'error'` ao registro do `Cancel`; a guarda de comentário no SQL
  já passa, sem bloco acima de cinco linhas.

---

## Contexto

As `spt` 920 e 930 da demonstração passam à etapa 2 do `Cancel` o erro recebido, e não o da recusa. As duas `spx` comparam estado e ação por literal, e a `spx_idempotency` relê a chave numa subconsulta. O `50500` do template não diz qual rotina falhou. A guarda de comentário não olha o SQL. Regras 116 a 120 da especificação de feature (FEAT).

## Instrução

- **Cenário 95:** os quatro casos do `Cancel` sobre a 920 e a 930; e a inspeção do corpo das duas `spx` em `pg_proc`.
- **Cenário 96:** a `spt` que chama uma `spx` que falha com `22023`; o teste de conformidade do template rodando sobre 910, 920 e 930; a guarda de comentário sobre `app/sql/postgresql/`, com os três testes de `NF18`.
- Rodar antes o `LogRoutineTests` e o `IdempotencyRoutineTests` e registrar no Status que estão verdes: são a regressão da TASK-100.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Sql/SampleReversalTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SampleNoteTests.cs ou um arquivo novo para a 930 — modificar ou criar
- app/dotnet/tests/Bks.Engine.Tests/Sql/RoutineShapeTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SptTemplateTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Architecture/CommentBudgetDetector.cs e CommentBudgetTests.cs — modificar

## Critério de aceite

Os testes novos falham pelo estado de hoje. O `LogRoutineTests` e o `IdempotencyRoutineTests` estão verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 95 e 96
- [x] Os testes que já existiam seguem verdes; os novos falham pelo motivo previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
