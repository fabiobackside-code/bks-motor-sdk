---
relacionada: [ADR-006, ADR-039, ADR-040, ADR-053, ADR-054]
---
# Task — TASK-071: Testar a [20] e o executor

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — a `[20]` e o executor
**Agente:** implementador
**Dependências:** TASK-070
**Status:** Concluída em 2026-11-23, em vermelho: `total: 387 · falhou: 34 · ignorados: 0`, os 34 nos
testes novos. Dois casos novos já passam, porque a TASK-070 cobriu a fábrica do envelope: a exceção dela
vira `50002`, e o cancelamento dela propaga. O segundo bloco do cenário 58, o `Cancel`, fica vermelho até
a TASK-078. O `NoteRow` do kit passou a levar o `input_schema` da nota com `text`, por decisão do autor. O
ponto da máscara é `ActionMask.Compose(action, writesLog, ruleInSpt)`, em `Internal/Domain/`, e devolve
`ActionShape`. Na saída vazia do `Confirm`, o cenário 28 usa `p_payload_out` nulo.

---

## Contexto

Há uma base de executor só, que conduz validar, regra, executar e confirmar, para gravação e para
consulta. A linha do catálogo decide três coisas: `writes_log` liga o bit 16, `uses_idempotency` liga a
`[20]`, e `rule_in_spt` faz a base pular o `ApplyRuleAsync`. O motor informa o modo da regra à `spt` em
toda chamada, pelo `p_context` `{"bks": {"rule_in_spt": <valor>}}`. A `[20]` consulta a chave e pede o
estado 1; `p_rows = 0` e desfecho diferente de 0 recusam com `40008`.

As regras são as 24 a 36, 45, 46, 50, 51 e 79 da FEAT (especificação de feature). Os testes são
unitários, com os dublês das portas internas; o catálogo dublado declara as três colunas de cada caso. A
compensação fica na TASK-077.

## Instrução

- **Cenário 7:** dependência `Scoped` do executor, uma instância por sessão.
- **Cenário 15:** uso concorrente da mesma sessão, com o runner dublê segurando o `Execute`.
- **Cenário 26:** as três chamadas registradas pelo runner dublê, com máscara, `transaction_id`, estados
  e o `p_context` com `rule_in_spt` falso.
- **Cenário 28:** a herança da saída.
- **Cenário 34:** a segunda chamada ao `BksSptCall<T>`, nos três casos da tabela.
- **Cenário 35:** as quatro linhas da tabela, exceções antes do `Execute`.
- **Cenário 42:** a montagem da máscara recusa `Execute | Confirm` com `40006`.
- **Cenário 58:** as máscaras com `writes_log` ligado e desligado, inclusive a do `Cancel`. O `Cancel`
  só é registrado aqui; a condução dele entra na TASK-078, e o segundo bloco fica vermelho até lá.
- **Cenário 59:** a porta da chave chamada só com `uses_idempotency`.
- **Cenário 60:** a chave informada no código sem idempotência não chega ao contexto nem ao runner.
- **Cenário 61:** o `ApplyRuleAsync` não chamado com `rule_in_spt`, e o `p_context` com o valor da coluna
  em cada chamada.
- **Bordas `E5` e `E6`:** a marca de chamada em curso solta depois do sucesso e depois da exceção.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/ExecutorFlowTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/CatalogSwitchTests.cs` — criar: os cenários 58 a
  61
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/SessionConcurrencyTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Internal/Domain/ActionMaskTests.cs` — criar

## Critério de aceite

Os testes novos falham porque o núcleo para depois do contrato e não há montagem de máscara nem de
`p_context`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste, em vermelho: 7, 15,
      26, 28, 34, 35, 42, 58, 59, 60 e 61; bordas `E5` e `E6`
- [x] Os testes que já existiam seguem verdes
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
