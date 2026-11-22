---
relacionada: [ADR-006, ADR-039, ADR-040, ADR-053, ADR-054]
---
# Task — TASK-075: Testar o caminho feliz ponta a ponta

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Hydrate a Finalize — a transação inteira
**Agente:** implementador
**Dependências:** TASK-074
**Status:** Pendente

---

## Contexto

Com as fases e o adaptador prontos, a transação roda de `IBksSession.ExecuteAsync` até o banco. Estes
testes são de integração, com a sessão aberta pelo host confiável sobre a base com o esquema, a
demonstração e as `spt` de teste. A convenção dos cenários é a do § 1 da especificação de teste. A
consulta é transação completa, com `Validate`, `Execute` e `Confirm`, e a linha do catálogo decide log,
idempotência e onde mora a regra.

## Instrução

Escrever os cenários 10, 16, 19, 21, 23, 24, 25, 27, 33, 37 e 63 e as bordas `E1`, `E2`, `E3`, `E12`,
`E15`, `E19` e `E20`, cada um com o resultado da especificação de teste.

O kit registra e grava no catálogo, cada um com as três colunas:

- a nota, a leitura da nota e a nota sem chave, da convenção;
- `SAMPLE.NOTE.NOLOG`, sobre `bks_sample.spt_sample_note`, com `writes_log` e `uses_idempotency` falsos;
- os dois códigos da paridade, `SAMPLE.PARITY.APP` e `SAMPLE.PARITY.SPT`, sobre
  `bks_test.spt_test_rule_parity`;
- uma transação por `spt` de teste, com as colunas da nota.

O executor de `SAMPLE.PARITY.APP` recusa no `ApplyRuleAsync` os textos do cenário 63; o de
`SAMPLE.PARITY.SPT` falha o teste se o `ApplyRuleAsync` for chamado.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/EndToEndTestKit.cs` — criar: motor, sessão e
  catálogo sobre a base
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/HappyPathTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/QueryTransactionTests.cs` — criar: a leitura da
  nota como transação completa e o `50600` sem log
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/RuleParityTests.cs` — criar

## Critério de aceite

Os testes escritos rodam contra o motor real. Os que falham apontam o que falta ligar entre as fases; os
que já passam ficam registrados no Status desta task, com o motivo.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste: 10, 16, 19, 21, 23,
      24, 25, 27, 33, 37 e 63; bordas `E1`, `E2`, `E3`, `E12`, `E15`, `E19` e `E20`
- [ ] Os testes que já existiam seguem verdes
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo
