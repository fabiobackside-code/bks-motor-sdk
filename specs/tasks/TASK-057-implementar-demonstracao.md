---
relacionada: [ADR-049, ADR-050, ADR-052]
---
# Task — TASK-057: Implementar a spt de demonstração

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-056
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

Os testes da TASK-056 estão vermelhos. Entram o schema `bks_sample`, a tabela `bks_sample.note` e as três `spt` da regra 23 da FEAT (especificação de feature) do esquema, escritas a partir do template da TASK-053. As três chamam `bks.spx_*` e ficam fora da instalação: rodam à parte, como manda a regra 2.

## Instrução

Criar os quatro scripts de `samples/`.

- `900-sample_schema.sql`: o schema `bks_sample` e a tabela `note`, com `tenant_id`, `transaction_id`, `text` não nulo e `confirmed`.
- `910-spt_sample_note.sql`: lê o texto do campo `text` do `p_payload`; `Validate` recusa texto vazio com `Business` `60100`; `Execute` grava a nota; `Confirm` a marca confirmada; `Cancel` a apaga; `c_persists := true`. Sem o campo `text`, o não nulo da nota falha dentro do bloco com `EXCEPTION`, e nada fica gravado.
- `920-spt_sample_note_reversal.sql`: lê a original do campo `original_transaction_id` do `p_payload` e a estorna pela `spx_reverse_transaction`, com a marca no `Execute` e o desfazer no `Cancel`.
- `930-spt_sample_note_read.sql`: lê a nota pelo campo `transaction_id` do `p_payload`; no `Execute`, a devolve em `p_payload_out` e não grava nada; `c_persists := false`.

As três seguem o template também no no-op: action `0` e o bit `16` sozinho devolvem `p_status` 0 sem gravar. Trazer ao `app/sql/README.md` o que a demonstração mostra, os campos do `p_payload` e como aplicá-la.

## Arquivos a criar ou modificar

- `app/sql/postgresql/samples/900-sample_schema.sql` — criar
- `app/sql/postgresql/samples/910-spt_sample_note.sql` — criar
- `app/sql/postgresql/samples/920-spt_sample_note_reversal.sql` — criar
- `app/sql/postgresql/samples/930-spt_sample_note_read.sql` — criar
- `app/sql/README.md` — modificar: a demonstração

## Critério de aceite

Fazer passar os testes da TASK-056, com a suíte inteira verde e `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes passando: Cenários 16, 17, 18 e 21; bordas `E2`, `E3`, `E13` e `E14`
- [x] Sem regressões nos testes existentes
- [x] `app/sql/README.md` e `app/dotnet/ARCHITECTURE.md` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção, também nos `--` do SQL: contrato e guarda, até cinco linhas por bloco, sem marca de severidade; o porquê no `README.md` de `app/sql/`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 283 · falhou: 0 · concluído com êxito: 283 · ignorados: 0
writing_guard app/sql/README.md app/dotnet/ARCHITECTURE.md → 0 achado(s)
```

As três `spt` repetem o template bloco a bloco. A de estorno passa `p_reversal_of` na etapa 1 do registro
e transforma a recusa da `spx_reverse_transaction` no `p_status` dela, lançando a exceção que desfaz o
bloco. A de consulta devolve `transaction_id`, `text` e `confirmed` em `p_payload_out`.
