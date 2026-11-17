---
relacionada: [ADR-049]
---
# Task — TASK-045: Implementar as tabelas do esquema

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-044
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

Os testes da TASK-044 estão vermelhos. Entram o schema `bks` e as cinco tabelas das regras 7 a 11 da FEAT (especificação de feature) do esquema. Vêm com elas a sequência `bks.transaction_id_seq`, os índices das regras 8 e 9 e o `COMMENT ON` em português de cada tabela e coluna (regra 6). Os nomes seguem a regra 5; a repetição segura, a regra 3. A sequência nasce em `030-business_log.sql`, junto da tabela que a usa, por decisão do autor em 2026-11-17.

Nada está publicado: desfazer é reverter os arquivos. Depois do 1.0.0, mudança no esquema entra só por `migrations/` (regra 4).

## Instrução

Criar os seis scripts de `tables/`, com `IF NOT EXISTS` em tabela, índice e sequência. `030-business_log.sql` cria `bks.transaction_id_seq` antes da tabela. Cada tabela leva a chave primária, os índices únicos e parciais e as restrições `CHECK` da regra dela:

- `business_log.status` só `P` ou `C`;
- `idempotency.status` de 1 a 4;
- `transaction_catalog.version` maior que zero e `timeout_seconds` não negativo.

Criar `migrations/` vazia, com `.gitkeep`. Abrir `app/sql/README.md` com a estrutura das pastas, a ordem de instalação e a posse das tabelas. Trazer ao `app/dotnet/ARCHITECTURE.md` a seção do esquema, com as tabelas.

## Arquivos a criar ou modificar

- `app/sql/postgresql/tables/000-schema.sql` — criar
- `app/sql/postgresql/tables/010-schema_version.sql` — criar
- `app/sql/postgresql/tables/020-transaction_catalog.sql` — criar
- `app/sql/postgresql/tables/030-business_log.sql` — criar: a sequência e a tabela
- `app/sql/postgresql/tables/040-idempotency.sql` — criar
- `app/sql/postgresql/tables/050-idempotency_attempt.sql` — criar
- `app/sql/postgresql/migrations/.gitkeep` — criar
- `app/sql/README.md` — criar
- `app/dotnet/ARCHITECTURE.md` — modificar: seção do esquema, as tabelas

## Critério de aceite

Fazer passar os testes de tabela da TASK-044, com a suíte inteira verde e `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes passando: Cenários 1, 6 e 7; bordas `E9` e `E12`
- [x] Sem regressões nos testes existentes
- [x] `app/sql/README.md` e `app/dotnet/ARCHITECTURE.md` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção, também nos `--` do SQL: contrato e guarda, até cinco linhas por bloco, sem marca de severidade; o porquê no `README.md` de `app/sql/`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 199 · falhou: 0 · concluído com êxito: 199 · ignorados: 0
writing_guard app/sql/README.md app/dotnet/ARCHITECTURE.md → 0 achado(s)
```

O `created_at` do `business_log`, do `idempotency` e da trilha ganhou `DEFAULT now()`, além do `NOT NULL`
que a FEAT pede: as rotinas das próximas TASKs não precisam informá-lo.
