---
relacionada: [ADR-049, ADR-051, ADR-052]
---
# Task — TASK-049: Implementar o registro e a recuperação da transação

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-048
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

Os testes da TASK-048 estão vermelhos. Entram `bks.fcn_idempotency_attempt`, `bks.spx_log_transaction` e `bks.spx_recover_transaction`, das regras 12, 14 e 15 da FEAT (especificação de feature) do esquema. A etapa 2 do `Confirm` e a do `Cancel` concluem a chave pela `bks.spx_idempotency`, da TASK-047.

## Instrução

Criar as três rotinas com `CREATE OR REPLACE` e `COMMENT ON` em português, com os parâmetros da regra de cada uma, nos nomes dela.

- `spx_log_transaction`: a tabela de etapas da regra 14; guarda no `UPDATE` do `Confirm` e do `Cancel`, com `p_rows = 0` e nada mudado quando a linha não bate.
- `p_action` recebe a máscara inteira: os bits `1` e `16` são ignorados, e tem de sobrar exatamente um bit entre `2`, `4` e `8`. Zero ou dois lançam `22023` com o nome da rotina, como `p_stage` fora de 1 e 2.
- A etapa 2 do `Confirm` conclui a chave com 2 e grava o `p_output` no `raw_data`, sem parâmetro novo.
- No `Cancel` sem `p_error`, o erro gravado na chave é `{"type": "Business", "code": 60999, "message": "A transação não foi executada", "source": "bks.spx_log_transaction"}`.
- `p_channel` nulo grava `''`, no log e na chave.
- `spx_recover_transaction` e `fcn_idempotency_attempt` só leem.

Trazer ao `app/dotnet/ARCHITECTURE.md` as duas etapas do log.

## Arquivos a criar ou modificar

- `app/sql/postgresql/functions/110-fcn_idempotency_attempt.sql` — criar
- `app/sql/postgresql/procedures/210-spx_log_transaction.sql` — criar
- `app/sql/postgresql/procedures/220-spx_recover_transaction.sql` — criar
- `app/sql/README.md` — modificar: as três rotinas na lista de objetos
- `app/dotnet/ARCHITECTURE.md` — modificar: as duas etapas do log

## Critério de aceite

Fazer passar os testes da TASK-048, com a suíte inteira verde e `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes passando: Cenários 10, 11, 12, 13 e 15; bordas `E1`, `E4`, `E5`, `E6`, `E10` e `E11`
- [x] Sem regressões nos testes existentes
- [x] `app/sql/README.md` e `app/dotnet/ARCHITECTURE.md` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção, também nos `--` do SQL: contrato e guarda, até cinco linhas por bloco, sem marca de severidade; o porquê no `README.md` de `app/sql/`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 224 · falhou: 0 · concluído com êxito: 224 · ignorados: 0
writing_guard app/sql/README.md app/dotnet/ARCHITECTURE.md → 0 achado(s)
```

A `spx_log_transaction` conclui a chave chamando a `spx_idempotency`, na mesma transação. A
`spx_recover_transaction` lança `22023` quando não recebe nem o id nem a chave.
