---
relacionada: [ADR-049, ADR-051, ADR-053, ADR-054]
---
# Task — TASK-133: Testar as rotinas SQL da chave, da recuperação, da guarda e do estorno

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — esquema SQL
**Agente:** testador
**Dependências:** TASK-132
**Status:** Concluída em 2026-12-04

---

## Contexto

As rotas da 4c-2 dependem de quatro mudanças no SQL: a chave com quem a abriu, a recuperação pela chave
sem linha no log, a guarda da etapa 1 do `Execute` e o NSU (número sequencial único) da original lido do contexto. Regras 18, 24,
32, 37, 38 e 42 da especificação de feature.

## Instrução

- `bks.idempotency` tem `user_id` e `device_id`; a `bks.spx_idempotency` os grava quando a chave nasce em
  andamento e não os muda depois.
- `bks.spx_recover_transaction` pela chave, sem linha no log, devolve `p_found` falso para o log e o estado,
  o usuário, o dispositivo e a idade da chave em segundos, medida pelo `now()` do banco.
- A etapa 1 do `Execute` na `bks.spx_log_transaction`, com chave concluída, devolve `p_rows` 0 e não
  insere. Com a chave em andamento, insere como hoje. Sem chave, insere como hoje.
- A `spt` gerada pelo template recusa com `60708` quando essa etapa devolve 0, e desfaz a transação.
- A `spt_sample_note_reversal` lê o NSU da original de `p_context ->> 'reversal_of'`.
- Reescrever os testes que fixam a assinatura antiga da recuperação e da chave e o NSU no payload do
  estorno (regra 43).

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Sql/IdempotencyRoutineTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/RecoveryTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/LogRoutineTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/ReversalRoutineTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/InstallationTests.cs — modificar

## Critério de aceite

Os testes novos e os reescritos falham pelo SQL atual; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 9 e 13, no SQL; 21
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Primeira tentativa. A chave e a recuperação ganharam testes de dono e de idade, a etapa 1 do `Execute`
ganhou testes de guarda (incluindo a espera pelo lock da chave com duas conexões), e as três `spt`
ganharam testes da recusa `60708`. Os parâmetros novos da recuperação se chamam `p_key_user_id`,
`p_key_device_id` e `p_key_age_seconds`, ao lado do `p_key_status`; os da chave, `p_user_id` e `p_device_id`.

Desvios dos arquivos listados:

- `SampleReversalTests.cs` e `SptTemplateTests.cs` foram reescritos para pôr o NSU (número sequencial
  único) da original no contexto, porque são eles que o punham no payload. O `ReversalRoutineTests.cs`
  não mudou: chama só a `bks.spx_reverse_transaction`, que não lê payload.
- `SqlRoutines.cs` ganhou o usuário e o dispositivo opcionais na escrita da chave e o `AgeKeyAsync`.
- `BksErrorCodesTests.cs` ganhou o `60708` na lista de códigos que o SQL escreve.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 823 · falhou: 22 · concluído com êxito: 801`. Os 22 são os previstos: 17 novos e 5
  reescritos (três da `spt_sample_note_reversal` e dois da recusa `60701` do estorno), todos falhando
  pela ausência do comportamento
