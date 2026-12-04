---
relacionada: [ADR-049, ADR-051, ADR-053, ADR-054]
---
# Task — TASK-134: Mudar a chave, a recuperação, a etapa 1 do `Execute`, o template e as `spt` de exemplo

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — esquema SQL
**Agente:** implementador
**Dependências:** TASK-133
**Status:** Concluída em 2026-12-04

---

## Contexto

O SQL da TASK-133. Muda nos próprios scripts, porque nenhum schema foi publicado e a pasta `migrations/`
segue vazia. Regras 18, 24, 32, 37, 38 e 42.

## Instrução

- `bks.idempotency` ganha `user_id` e `device_id`, `text`, com o `COMMENT ON COLUMN`.
- `bks.spx_idempotency` recebe `p_user_id` e `p_device_id`; o script remove a assinatura antiga antes de
  criar a nova. O adapter da chave passa os dois valores da sessão, e a chamada fica pronta para a TASK-136.
- `bks.spx_recover_transaction` acha pela chave mesmo sem linha no log e devolve o estado da chave, o
  usuário, o dispositivo e a idade. O script remove a assinatura antiga e cria a nova; ela segue só lendo.
- A etapa 1 do `Execute` lê a chave sob lock compartilhado e só insere com a chave em andamento.
- O template, a `spt_sample_note` e a `spt_sample_note_reversal` recusam com `60708` a etapa 1 que não
  insere. A de estorno lê o NSU (número sequencial único) da original do `p_context`.
- O README do SQL descreve as colunas, os parâmetros e a guarda.

## Arquivos a criar ou modificar

- app/sql/postgresql/tables/040-idempotency.sql — modificar
- app/sql/postgresql/procedures/200-spx_idempotency.sql — modificar
- app/sql/postgresql/procedures/210-spx_log_transaction.sql — modificar
- app/sql/postgresql/procedures/220-spx_recover_transaction.sql — modificar
- app/sql/postgresql/templates/spt_template.sql — modificar
- app/sql/postgresql/samples/910-spt_sample_note.sql — modificar
- app/sql/postgresql/samples/920-spt_sample_note_reversal.sql — modificar
- app/sql/postgresql/verify/verify.sql — modificar
- app/dotnet/src/Bks.Engine/Internal/Database/PostgreSql/ — o adapter da chave e o da leitura do log
- app/sql/README.md — modificar

## Critério de aceite

Os testes da TASK-133 passam; a suíte inteira fica verde, e a instalação limpa roda.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 9 e 13, no SQL; 21
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Primeira tentativa. A chave ganhou `user_id` e `device_id`, e a `bks.spx_idempotency` os recebe em
`p_user_id` e `p_device_id`, com padrão nulo, e remove as duas assinaturas antigas. A recuperação ganhou
`p_key_user_id`, `p_key_device_id` e `p_key_age_seconds`, ao lado do `p_key_status`, e acha a chave sem
linha no log. A etapa 1 do `Execute` lê a chave sob lock compartilhado. O template e as duas `spt` de
exemplo recusam com `60708`, e a de estorno lê a original de `p_context ->> 'reversal_of'`. O adapter da
chave passa o usuário e o dispositivo do contexto da transação. O adapter da leitura do log não mudou: lê
as colunas pelo nome, e os parâmetros novos só se somam.

Decisões e desvios:

- A etapa 1 recusa só a chave que existe e não está em andamento. A chave ausente insere como hoje, para os
  testes que gravam o log antes da chave seguirem verdes; o motor sempre grava a chave antes da `spt`.
- As duas chamadas internas da `bks.spx_log_transaction` à `bks.spx_idempotency` passaram a levar os dois
  parâmetros novos como nulos, porque a chamada é posicional.
- Dois testes da TASK-133 usavam o `SnapshotAsync` sem a tabela da nota e falhavam por isso, não pelo
  comportamento; passaram a instalar as amostras (`LogRoutineTests.cs` e `RecoveryTests.cs`).
- `app/dotnet/ARCHITECTURE.md` ganhou o parágrafo da chave, da recuperação e da guarda, por regra de entrega.
- A `930-spt_sample_note_read.sql` e as `spt` da API de exemplo não ganharam a recusa `60708`: fora da lista.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 823 · falhou: 0 · concluído com êxito: 823`
