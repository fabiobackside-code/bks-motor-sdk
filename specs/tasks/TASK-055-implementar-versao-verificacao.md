---
relacionada: [ADR-049]
---
# Task — TASK-055: Implementar a versão e a verificação do esquema

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-054
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

Os testes da TASK-054 estão vermelhos. Entram o script que grava a versão `1.0.0` em `bks.schema_version`, com `ON CONFLICT DO NOTHING` (regras 2 e 3 da FEAT (especificação de feature) do esquema), e o `verify/verify.sql` da regra 24. O motor não migra nem confere o schema (regra 4): a verificação é do consumidor.

## Instrução

Criar `version/990-schema_version_1_0_0.sql` com a linha `1.0.0` e uma descrição em português. Criar `verify/verify.sql`, que confere cada tabela, índice, sequência e rotina da tabela "Entidades e Value Objects" da FEAT e a versão `1.0.0`. A falta de um objeto lança exceção cuja mensagem traz o nome dele. Trazer ao `app/sql/README.md` a versão e como rodar a verificação.

## Arquivos a criar ou modificar

- `app/sql/postgresql/version/990-schema_version_1_0_0.sql` — criar
- `app/sql/postgresql/verify/verify.sql` — criar
- `app/sql/README.md` — modificar: a versão e a verificação

## Critério de aceite

Fazer passar os testes da TASK-054, com a suíte inteira verde e `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes passando: Cenários 2, 3, 4 e 5
- [x] Sem regressões nos testes existentes
- [x] `app/sql/README.md` e `app/dotnet/ARCHITECTURE.md` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção, também nos `--` do SQL: contrato e guarda, até cinco linhas por bloco, sem marca de severidade; o porquê no `README.md` de `app/sql/`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 271 · falhou: 0 · concluído com êxito: 271 · ignorados: 0
writing_guard app/sql/README.md app/dotnet/ARCHITECTURE.md → 0 achado(s)
```

O `verify.sql` é um bloco `DO`: confere as cinco tabelas, a sequência, os quatro índices nomeados e as seis
rotinas, e por fim a versão `1.0.0`.
