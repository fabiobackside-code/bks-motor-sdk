---
relacionada: [ADR-016, ADR-052, ADR-060]
---
# Task — TASK-100: Corrigir o SQL do motor

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-099
**Status:** Pendente

---

## Contexto

Regras 116 a 120 da especificação de feature (FEAT). Sem função nova no banco no caminho do log, sem coluna nova e sem migração: as rotinas mudam por dentro, e a assinatura fica.

## Instrução

- Na 920 e na 930, passar à etapa 2 o `CASE WHEN v_transition = c_cancel THEN coalesce(p_payload -> 'error', p_error) ELSE p_error END`, como o template.
- Declarar `c_pending`, `c_done`, `c_failed`, `c_waiting` e `c_cancel` como `CONSTANT` nas duas `spx` e trocar os literais. Tirar a variável que recebe o `p_rows` e nunca é lida, sem mudar a assinatura da `spx_idempotency`.
- Reorganizar a `spx_log_transaction` por transição, com um bloco marcado por transição. Tirar a subconsulta da `spx_idempotency`, usando o `transaction_id` lido pelo `FOR UPDATE`.
- Acrescentar ao `50500` do template o campo `routine`, a primeira rotina do `PG_EXCEPTION_CONTEXT`, com nome e linha, sem a mensagem do banco. Levar o mesmo bloco às `spt` da demonstração que copiam o handler.
- Ajustar o que a guarda de comentário acusar no SQL do motor.

## Arquivos a criar ou modificar

- app/sql/postgresql/samples/920-spt_sample_note_reversal.sql e 930-spt_sample_note_read.sql — modificar
- app/sql/postgresql/procedures/200-spx_idempotency.sql e 210-spx_log_transaction.sql — modificar
- app/sql/postgresql/templates/spt_template.sql e samples/910-spt_sample_note.sql — modificar

## Critério de aceite

Os cenários 95 e 96 passam. O `LogRoutineTests` e o `IdempotencyRoutineTests` seguem verdes sem mudança de asserção. A suíte segue verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 95 e 96
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
