---
relacionada: [ADR-049, ADR-051, ADR-052]
---
# Task — TASK-048: Testar o registro e a recuperação da transação

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-047
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

A `bks.spx_log_transaction` escreve o log em duas etapas por action, e a guarda que não acha a linha devolve `p_rows = 0` sem mudar nada (regra 14 da FEAT (especificação de feature) do esquema). A `bks.spx_recover_transaction` lê o log pelo id ou pela chave (regra 15). A `bks.fcn_idempotency_attempt` devolve a trilha da chave em ordem de `sequence`, só metadados (regra 12). Parâmetro fora do domínio lança `22023` com o nome da rotina (regra 17).

As actions são o bitmask da regra 20: `1` `Validate`, `2` `Execute`, `4` `Confirm`, `8` `Cancel`, `16` registro. A `spx_log_transaction` recebe a máscara inteira, ignora os bits `1` e `16` e exige exatamente um bit de transição.

## Instrução

Escrever, em vermelho, os testes das duas etapas do `Execute`, do `Confirm` e do `Cancel`, da recuperação, da trilha e do parâmetro fora do domínio, com o kit da TASK-044. O cabeçalho do cenário é `u-1` e `dev-1`. A chave de partida com estado 1 e a trilha de 1, 4 e 2 são montadas por `spx_idempotency`.

Asserções que as decisões de 2026-11-17 fixam:

- cenário 10: as chamadas usam a máscara com os bits ignorados, `Execute | Register` (`18`);
- cenário 11: depois da etapa 2 do `Confirm`, o `raw_data` da chave é igual ao `p_output` passado;
- cenário 12: sem `p_error`, o erro da chave tem `source` igual a `bks.spx_log_transaction`;
- cenário 15: além das três linhas da tabela, `p_action = 16`, sem bit de transição, também lança `22023`.

A linha `spx_idempotency` com `p_status = 7` do cenário 15 já passa ao ser escrita, porque a rotina entrou na TASK-047; as outras ficam vermelhas.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Sql/LogRoutineTests.cs` — criar: cenários 10, 11 e 12 e as bordas do log
- `app/dotnet/tests/Bks.Engine.Tests/Sql/RecoveryTests.cs` — criar: cenário 13
- `app/dotnet/tests/Bks.Engine.Tests/Sql/RoutineDomainTests.cs` — criar: cenário 15

## Critério de aceite

Ter os testes dos cenários 10 a 13, um por linha da tabela do cenário 15 mais o de zero bits de transição, e um por borda listada. O de `E10` grava e lê um `input` de um megabyte inteiro. Todos falham porque as rotinas não existem, salvo a linha da `spx_idempotency` no cenário 15.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes escritos como teste, em vermelho: Cenários 10, 11, 12, 13 e 15; bordas `E1`, `E4`, `E5`, `E6`, `E10` e `E11`
- [x] Os testes que já existiam seguem verdes; os novos falham por falta das rotinas até a TASK-049
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 224 · falhou: 15 · concluído com êxito: 209 · ignorados: 0
```

São 16 testes novos. O da `spx_idempotency` com `p_status = 7` já passa. Os outros 15 falham porque
`bks.spx_log_transaction` e `bks.fcn_idempotency_attempt` não existem: 12 com `42883` direto e 3 do
cenário 15 com `42883` no lugar do `22023` esperado.

## A forma de chamada que os testes fixam

A TASK-049 implementa as rotinas nesta forma; os testes chamam por nome e leem a linha de saída do `CALL`.

- **`bks.spx_log_transaction`:** obrigatórios `p_stage`, `p_action`, `p_tenant_id`, `p_channel`,
  `p_idempotency_key`, `p_user_id`, `p_device_id` e `p_transaction_code`. Com padrão nulo: `p_approver_id`,
  `p_reference_date`, `p_context`, `p_input`, `p_output`, `p_error` e `p_reversal_of`. São `INOUT`, com
  padrão nulo: `p_transaction_id` e `p_rows`. Nas etapas do `Confirm` e do `Cancel`, a linha é achada por
  `p_transaction_id`, e a chave, por `p_tenant_id`, `p_channel` e `p_idempotency_key`.
- **`bks.spx_recover_transaction`:** entram `p_tenant_id` e, por id ou pela chave, `p_transaction_id`,
  `p_channel` e `p_idempotency_key`, todos `INOUT` com padrão nulo. A saída, também `INOUT` com padrão
  nulo, traz `p_found`, `p_user_id`, `p_device_id`, `p_approver_id`, `p_reference_date`, `p_context`,
  `p_transaction_code`, `p_status`, `p_reversed_at`, `p_reversal_transaction_id`, `p_reversal_of`,
  `p_info_execute`, `p_created_at`, `p_completed_at` e `p_key_status`.
- **`bks.fcn_idempotency_attempt`:** devolve `sequence`, `action`, `status`, `transaction_id`, `code`,
  `message` e `created_at`, em ordem de `sequence`.
