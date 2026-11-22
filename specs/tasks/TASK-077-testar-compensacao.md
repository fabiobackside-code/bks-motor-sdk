---
relacionada: [ADR-005, ADR-039, ADR-052, ADR-053, ADR-054]
---
# Task — TASK-077: Testar a compensação e o desfecho incerto

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — `CancelAsync` e a recusa da corrida
**Agente:** implementador
**Dependências:** TASK-076
**Status:** Pendente

---

## Contexto

A base chama `CancelAsync` quando algo falha depois do `Execute` bem-sucedido, em toda transação,
consulta inclusive. O `Cancel` leva o bit 16 só no código com `writes_log`. Tempo esgotado no `Execute`
ou no `Confirm` não compensa; o cancelamento da chamada compensa antes de propagar. A corrida na mesma
chave recusa com `40008`. São as regras 20, 25, 26, 37 a 44 e 79 da FEAT (especificação de feature).

## Instrução

- **Cenário 22:** saída fora do `output_schema` no `Execute` e no `Confirm`, integração.
- **Cenários 29, 30 e 31:** compensação pela ação do `Execute`, pela recusa do `Confirm` e o `Cancel` que
  falha, integração. O executor do cenário 29 não tem `try` nem `catch`.
- **Cenário 32:** cancelamento entre `Execute` e `Confirm`, unitário, com o runner dublê.
- **Cenário 55:** a corrida, integração, com a porta da chave envolvida por um dublê que segura as duas
  sessões depois da consulta.
- **Cenário 56:** tempo esgotado no `Confirm`, integração.
- **Cenário 62:** compensação na leitura da nota, sem log e sem idempotência, integração, com a máscara
  `8`.
- **Bordas `E4`, `E7` e `E9`**, com o resultado da tabela de bordas. A `E4` repete a corrida cem vezes, sem
  sincronização forçada. A `E7` derruba a conexão por `pg_terminate_backend` entre o `Execute` e o
  `Confirm`.

O segundo bloco do cenário 58, escrito na TASK-071, também depende desta compensação.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/CompensationTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/UncertainOutcomeTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/KeyRaceTests.cs` — criar

## Critério de aceite

Os testes de compensação falham porque a base ainda não chama o `Cancel`. Os da corrida e do tempo
esgotado podem já passar: o Status desta task registra quais, e por quê.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste: 22, 29, 30, 31, 32,
      55, 56 e 62; bordas `E4`, `E7` e `E9`
- [ ] Os testes que já existiam seguem verdes
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo
