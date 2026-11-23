---
relacionada: [ADR-052, ADR-053, ADR-054]
---
# Task — TASK-061: Criar as spt de teste em bks_test

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Setup
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-060
**Status:** Concluída em 2026-11-23, na segunda tentativa do LOOP-4: `0 Aviso(s)`, `total: 317 · falhou: 0 · ignorados: 0`. O kit abre as bases de teste sem pool, porque os 16 testes novos esgotaram as conexões do contêiner

---

## Contexto

A especificação de teste da 4a usa onze `spt` de teste, no schema `bks_test`, para provocar o que a
demonstração não provoca: recusa no `Confirm`, falha no `Cancel`, tempo esgotado, erro fora da faixa e a
regra na `spt`. A lista está no § 5 dela. Elas são da suíte e ficam fora do artefato de scripts do motor.
Todas seguem o template, já com as mudanças da TASK-060, e declaram `c_persists := true`.

`spt_test_rule_parity` é a nota com os pontos de regra preenchidos. Ela decide o modo só pelo
`p_context`, como o template: `{"bks": {"rule_in_spt": true}}` liga a regra, e qualquer outro valor a
deixa desligada. Ela não lê o catálogo.

## Instrução

Escrever um script só, `bks_test.sql`, que cria o schema `bks_test` e as onze `spt`, cada uma com o
comportamento da tabela do § 5 da especificação de teste. Os códigos de negócio são `62202`, `62204`,
`62207` e `62208`; o `59000` só em `spt_test_business_59000`. As que dormem usam `pg_sleep(2)` no bloco
indicado. Em `spt_test_rule_parity`, o ponto de regra do `Validate` recusa `"recusar"` com `62207`, e o
do `Execute` recusa `"recusar-no-execute"` com `62208`, só com o modo ligado no `p_context`.

Acrescentar ao kit de `Sql/` o método que aplica esse script numa base já instalada, como já faz com
`samples/`.

Escrever um teste de fumaça por `spt`: aplica o script e chama a `spt` com a máscara do bloco que ela
exercita, conferindo o `p_status` esperado. As duas que dormem são chamadas sem tempo limite no fumaça. O
fumaça de `spt_test_rule_parity` é o segundo bloco do cenário 65: o `Validate` com `"recusar"` e os
quatro `p_context` da tabela do cenário.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Sql/Scripts/bks_test.sql` — criar, copiado para a saída do build
- `app/dotnet/tests/Bks.Engine.Tests/Sql/SqlTestKit.cs` — modificar: aplicar `bks_test`
- `app/dotnet/tests/Bks.Engine.Tests/Sql/TestProcedureSmokeTests.cs` — criar

## Critério de aceite

O script aplica sem erro numa base com o esquema e a demonstração, duas vezes seguidas. Os onze testes de
fumaça passam, e a suíte inteira segue verde com `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes escritos e passando: o segundo bloco do 65
- [x] Sem regressões nos testes existentes
- [x] O script de teste não entra em `app/sql/`
- [x] Comentários seguem a convenção, também nos `--` do SQL
- [x] Task marcada como Concluída neste arquivo
