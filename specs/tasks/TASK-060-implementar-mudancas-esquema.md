---
relacionada: [ADR-052, ADR-053, ADR-054]
---
# Task — TASK-060: Implementar as mudanças do esquema

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-059
**Status:** Concluída em 2026-11-23, na primeira tentativa do LOOP-4: `0 Aviso(s)`, `total: 301 · falhou: 0 · ignorados: 0`

---

## Contexto

Os testes da TASK-059 estão vermelhos. As seis mudanças vão nos scripts já entregues, sem migração: nada
foi publicado, pela regra 62 da FEAT (especificação de feature). A regra de repetição segura da
instalação continua: rodar duas vezes não falha.

## Instrução

- **`200-spx_idempotency.sql`:** acrescentar `INOUT p_rows integer DEFAULT NULL` ao fim da lista. Pedir o
  estado 1 numa chave que existe sai com `p_rows = 0`, sem mudar a chave e sem linha na trilha. Os demais
  caminhos saem com `p_rows = 1`. As recusas com `22023` não mudam.
- A assinatura muda: o `COMMENT ON PROCEDURE` passa à assinatura nova, e o script não deixa a assinatura
  antiga instalada. Conferir `verify/verify.sql` e o teste de cobertura de comentário.
- **`210-spx_log_transaction.sql`:** na etapa 2 do `Confirm`, o `raw_data` recebe
  `coalesce(p_output, info_execute->'output')`. Na etapa 2 do `Confirm` e na do `Cancel`, a chamada à
  `spx_idempotency` só acontece com `p_idempotency_key` não nulo. As chamadas à `spx_idempotency`
  continuam válidas com o parâmetro novo.
- **`020-transaction_catalog.sql`:** as colunas `writes_log`, `uses_idempotency` e `rule_in_spt`,
  `boolean NOT NULL` sem `DEFAULT`, cada uma com `COMMENT ON COLUMN`, e a restrição
  `ck_transaction_catalog_idempotency_requires_log CHECK (writes_log OR NOT uses_idempotency)`.
- **`030-business_log.sql`:** `idempotency_key` sem `NOT NULL`. O índice `ux_business_log_key` fica como
  está. O `COMMENT ON COLUMN` diz que a chave é nula no código com log e sem idempotência.
- **`templates/spt_template.sql`:** no `Cancel`, a etapa 2 do registro recebe `p_payload->'error'` como
  `p_error`, quando presente; sem ele, segue o `p_error` de hoje. Uma variável lê uma vez
  `coalesce((p_context->'bks'->>'rule_in_spt')::boolean, false)`. O ponto de regra do `Validate` e o do
  `Execute` só agem com ela verdadeira. A recusa segue a orientação que o template já dá em cada bloco.
  O template não lê `bks.transaction_catalog`.
- **`samples/910-spt_sample_note.sql`:** a mudança do `Cancel`. A demonstração não ganha regra na `spt`.
- Ajustar os testes antigos que gravam linha no catálogo, ou que chamam a `spx_idempotency`, só se a
  mudança os quebrar, sem mudar o que eles provam. `InstallationTests` e `verify/verify.sql` conferem as
  colunas novas, se já conferem as do catálogo.
- Registrar as mudanças no `app/sql/README.md` e na seção do esquema do `app/dotnet/ARCHITECTURE.md`. O
  README diz, para quem escreve uma `spt`, quando preencher o ponto de regra e de onde vem o modo.

## Arquivos a criar ou modificar

- `app/sql/postgresql/procedures/200-spx_idempotency.sql` — modificar
- `app/sql/postgresql/procedures/210-spx_log_transaction.sql` — modificar
- `app/sql/postgresql/tables/020-transaction_catalog.sql` — modificar
- `app/sql/postgresql/tables/030-business_log.sql` — modificar
- `app/sql/postgresql/templates/spt_template.sql` — modificar
- `app/sql/postgresql/samples/910-spt_sample_note.sql` — modificar
- `app/sql/postgresql/verify/verify.sql` — modificar, se conferir assinatura ou colunas
- `app/dotnet/tests/Bks.Engine.Tests/Sql/InstallationTests.cs` — modificar, se gravar ou conferir o
  catálogo
- `app/sql/README.md` — modificar
- `app/dotnet/ARCHITECTURE.md` — modificar: seção do esquema

## Critério de aceite

Os testes da TASK-059 passam, e a suíte de `Sql/` inteira segue verde, com `ignorados: 0`. É o cenário 47.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes passando: 45, 46, 47, 54, 57, 64 e o
      primeiro bloco do 65
- [x] Sem regressões nos testes existentes
- [x] `app/sql/README.md` e `app/dotnet/ARCHITECTURE.md` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção, também nos `--` do SQL: contrato e guarda, até cinco linhas por
      bloco, sem marca de severidade
- [x] `writing_guard` sem achado nos dois documentos
- [x] Task marcada como Concluída neste arquivo

Nota de decisão: as mudanças emendam o contrato das rotinas, do catálogo e da `spt` fechado para o
esquema.
