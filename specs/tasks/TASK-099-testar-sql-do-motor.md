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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 95 e 96
- [ ] Os testes que já existiam seguem verdes; os novos falham pelo motivo previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
