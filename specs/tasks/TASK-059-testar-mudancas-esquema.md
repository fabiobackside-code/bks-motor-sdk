---
relacionada: [ADR-052, ADR-053, ADR-054]
---
# Task — TASK-059: Testar as mudanças do esquema

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** nenhuma
**Status:** Concluída em 2026-11-22: 18 testes novos, 16 em vermelho pelo motivo certo, 2 de guarda verdes;
`0 Aviso(s)`, `total: 301 · falhou: 16`, os 283 anteriores verdes

---

## Contexto

A FEAT (especificação de feature) da 4a muda seis peças do esquema já entregue, pelas regras 59 a 62 e
81 a 83:

- `bks.spx_idempotency` ganha `INOUT p_rows integer DEFAULT NULL`. Pedir o estado 1 numa chave que já
  existe não muda nada, não grava trilha e devolve `p_rows = 0`; os demais caminhos devolvem 1;
- `bks.spx_log_transaction`, na etapa 2 do `Confirm`, grava no `raw_data` a saída do `Confirm` ou, vazia,
  o `output` do `info_execute`;
- o bloco `Cancel` do template e o de `bks_sample.spt_sample_note` passam à etapa 2 do registro o
  `p_payload->'error'`, quando presente;
- `bks.transaction_catalog` ganha `writes_log`, `uses_idempotency` e `rule_in_spt`, `boolean NOT NULL`
  sem valor padrão, e a restrição de tabela `ck_transaction_catalog_idempotency_requires_log`;
- `bks.business_log.idempotency_key` aceita nulo, e a `bks.spx_log_transaction` não conclui a chave
  quando ela é nula;
- o template ganha o ponto de regra no bloco `Validate` e no bloco `Execute`, condicionado a
  `p_context->'bks'->>'rule_in_spt'`. A `spt` não lê o catálogo.

Os testes usam o kit de `tests/Bks.Engine.Tests/Sql/`, já entregue, sobre `postgres:18-alpine`.

## Instrução

Escrever em vermelho:

- **Cenário 54**, em `IdempotencyRoutineTests`: os três blocos do cenário, conferindo `p_rows`, o estado
  da chave e a contagem da trilha;
- **Cenário 45**, em `LogRoutineTests`: a etapa 2 do `Confirm` com `p_output` nulo e com `p_output`
  preenchido, conferindo o `raw_data`;
- **Cenário 46**, em `SampleNoteTests`: o `Cancel` com e sem `error` no `p_payload`, conferindo o erro da
  chave. Em `SptTemplateTests`, o teste que lê o template e confere que a etapa 2 do bloco `Cancel` recebe
  `p_payload->'error'`;
- **Cenário 57**, em `TableConstraintTests`: as três colunas lidas em `information_schema.columns` e as
  sete linhas da tabela do cenário, conferindo o `SQLSTATE` e o nome da restrição;
- **Cenário 64**, em `LogRoutineTests`: os três blocos, com `p_idempotency_key` nulo;
- **Cenário 65**, primeiro bloco, em `SptTemplateTests`: o ponto de regra nos blocos `Validate` e
  `Execute`, condicionado a `p_context->'bks'->>'rule_in_spt'`, e nenhuma menção a
  `bks.transaction_catalog` no template. O segundo bloco é da TASK-061;
- **Cenário 47**: nenhum teste novo. É a suíte de `Sql/` inteira, que precisa seguir verde na TASK-060.

Os testes chamam as rotinas por nome de parâmetro, como os já existentes.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Sql/IdempotencyRoutineTests.cs` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/Sql/LogRoutineTests.cs` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/Sql/SampleNoteTests.cs` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/Sql/SptTemplateTests.cs` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/Sql/TableConstraintTests.cs` — modificar

## Critério de aceite

Os testes novos falham pelo motivo certo. São eles:

- `p_rows` inexistente na `spx_idempotency`;
- `raw_data` nulo com `p_output` nulo;
- a chave com `60999` no lugar do erro do `p_payload`;
- o template sem `p_payload->'error'` e sem o ponto de regra;
- as três colunas ausentes no catálogo;
- a chave nula recusada pelo log.

Os testes que já existiam seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste, em vermelho: 45, 46,
      54, 57, 64 e o primeiro bloco do 65; o cenário 47 fica para a TASK-060
- [x] Os testes que já existiam seguem verdes
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
