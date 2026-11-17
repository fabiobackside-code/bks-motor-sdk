---
relacionada: [ADR-049, ADR-052]
---
# Task — TASK-051: Implementar a marca e o desfazer do estorno

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-050
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

Os testes da TASK-050 estão vermelhos. Entra `bks.spx_reverse_transaction`, da regra 16 da FEAT (especificação de feature) do esquema, com as recusas `60600` a `60604`. A recusa é de regra e nunca exceção; parâmetro fora do domínio, sim, lança `22023` (regra 17).

## Instrução

Criar a rotina com `CREATE OR REPLACE` e `COMMENT ON` em português, com `p_rows` de saída ao lado de `p_error`.

- Na marca, recusar na ordem da tabela da regra 16 e, sem recusa, gravar `reversed_at` e `reversal_transaction_id` na original.
- No desfazer, recusar o estorno já confirmado com `60604` e limpar a marca só quando `reversal_transaction_id` da original for o estorno informado.
- Desfazer por um estorno que não marcou a original devolve `p_rows = 0`, sem `p_error`, e nada muda.
- A recusa preenche `p_error` com `type`, `code`, `message` e `source` igual a `bks.spx_reverse_transaction`, e nada muda.

Trazer ao `app/dotnet/ARCHITECTURE.md` a marca de estorno.

## Arquivos a criar ou modificar

- `app/sql/postgresql/procedures/230-spx_reverse_transaction.sql` — criar
- `app/sql/README.md` — modificar: a rotina na lista de objetos e os códigos de recusa
- `app/dotnet/ARCHITECTURE.md` — modificar: a marca de estorno

## Critério de aceite

Fazer passar os testes da TASK-050, com a suíte inteira verde e `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes passando: Cenário 14; borda `E7`
- [x] Sem regressões nos testes existentes
- [x] `app/sql/README.md` e `app/dotnet/ARCHITECTURE.md` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção, também nos `--` do SQL: contrato e guarda, até cinco linhas por bloco, sem marca de severidade; o porquê no `README.md` de `app/sql/`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 231 · falhou: 0 · concluído com êxito: 231 · ignorados: 0
writing_guard app/sql/README.md app/dotnet/ARCHITECTURE.md → 0 achado(s)
```

A marca trava a linha da original com `FOR UPDATE` antes de checar as recusas. Parâmetro obrigatório nulo
lança `22023` com o nome da rotina.
