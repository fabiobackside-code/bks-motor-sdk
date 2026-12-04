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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 9 e 13, no SQL; 21
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
