---
relacionada: [ADR-042, ADR-049, ADR-053]
---
# Task — TASK-121: Mudar a chave, a recuperação e o template

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — SQL
**Agente:** implementador
**Dependências:** TASK-120
**Status:** Concluída em 2026-12-03

---

## Contexto

As mudanças de SQL da 4c-1, nos próprios scripts, sem migração. Regras 9, 31, 33 e 34.

## Instrução

- `200-spx_idempotency.sql`: `raw_data` gravado também no estado 4.
- `220-spx_recover_transaction.sql`: remover e criar de novo, com as saídas novas; atualizar o `COMMENT ON`.
- `spt_template.sql`, `910-spt_sample_note.sql` e `920-spt_sample_note_reversal.sql`: na etapa 1 que não acha a linha, `p_status := 60701` e `p_error` com `type`, `code`, `message` e `source`.
- README do SQL: a chave em 4, as saídas da recuperação e a recusa da etapa 1.

## Arquivos a criar ou modificar

- app/sql/postgresql/procedures/200-spx_idempotency.sql — modificar
- app/sql/postgresql/procedures/220-spx_recover_transaction.sql — modificar
- app/sql/postgresql/templates/spt_template.sql — modificar
- app/sql/postgresql/samples/910-spt_sample_note.sql — modificar
- app/sql/postgresql/samples/920-spt_sample_note_reversal.sql — modificar
- app/sql/README.md — modificar

## Critério de aceite

Os cenários 20 e 21 passam; a instalação limpa roda; a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 20, 21
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na primeira tentativa do LOOP-4. A `bks.spx_idempotency` grava `raw_data` no estado 4, também
na chave nova. A `bks.spx_recover_transaction` é apagada e criada com `p_info_confirm` e `p_info_cancel`.
A etapa 1 sem linha do `Confirm` e do `Cancel` recusa com `60701` no template e nas duas `spt` de exemplo.
O README do SQL passou a descrever os três pontos.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 734 · falhou: 0 · ignorados: 0`
