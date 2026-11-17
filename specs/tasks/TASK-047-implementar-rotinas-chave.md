---
relacionada: [ADR-049, ADR-052]
---
# Task — TASK-047: Implementar as rotinas da chave de idempotência

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-046
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

Os testes da TASK-046 estão vermelhos. Entram `bks.fcn_idempotency` e `bks.spx_idempotency`, das regras 12 e 13 da FEAT (especificação de feature) do esquema. Parâmetro fora do domínio lança exceção com `ERRCODE` `22023` e uma mensagem que nomeia a rotina e o parâmetro (regra 17). Gravar estado numa chave concluída, ou 2 e 3 numa chave ausente, é erro de programação do motor e também lança `22023`, não recusa de regra.

## Instrução

Criar as duas rotinas com `CREATE OR REPLACE` e `COMMENT ON` em português na rotina. A `spx_idempotency` não abre transação e lança `22023`, sem mudar nada, em três casos:

- chave ausente com estado 2 ou 3;
- chave já concluída, com 2 ou 3;
- `p_status` fora de 1 a 4.

Cada chamada que muda o estado acrescenta uma linha em `bks.idempotency_attempt`, com `sequence` crescente por chave. Trazer ao `app/dotnet/ARCHITECTURE.md` a tradução do estado da chave no `outcome`.

## Arquivos a criar ou modificar

- `app/sql/postgresql/functions/100-fcn_idempotency.sql` — criar
- `app/sql/postgresql/procedures/200-spx_idempotency.sql` — criar
- `app/sql/README.md` — modificar: as duas rotinas na lista de objetos
- `app/dotnet/ARCHITECTURE.md` — modificar: a tradução do estado da chave

## Critério de aceite

Fazer passar os testes da TASK-046, com a suíte inteira verde e `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes passando: Cenários 8 e 9; borda `E8`
- [x] Sem regressões nos testes existentes
- [x] `app/sql/README.md` e `app/dotnet/ARCHITECTURE.md` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção, também nos `--` do SQL: contrato e guarda, até cinco linhas por bloco, sem marca de severidade; o porquê no `README.md` de `app/sql/`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 208 · falhou: 0 · concluído com êxito: 208 · ignorados: 0
writing_guard app/sql/README.md app/dotnet/ARCHITECTURE.md → 0 achado(s)
```

A `bks.fcn_idempotency` é `LANGUAGE sql STABLE` e devolve sempre uma linha. A `bks.spx_idempotency`
trava a linha da chave com `FOR UPDATE` antes de decidir, e a linha da trilha herda o `transaction_id`
gravado na chave quando a chamada não o traz.
