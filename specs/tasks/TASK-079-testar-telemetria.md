---
relacionada: [ADR-025, ADR-048, ADR-053, ADR-054]
---
# Task — TASK-079: Testar a telemetria da execução

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-078
**Status:** Pendente

---

## Contexto

O motor abre um span por operação da 4a, com os nomes como constantes públicas de `BksDiagnostics`. A
tabela de spans está na regra 68 da FEAT (especificação de feature). `step.20` e
`bks.idempotency.check` só existem no código com `uses_idempotency`. O span `bks.transaction.execute` já
existe desde a TASK-068; aqui entram os internos. As métricas são da FEAT de telemetria.

## Instrução

- Acrescentar à lista aprovada as constantes novas de `BksDiagnostics`: `step.20`, `step.40`,
  `bks.catalog.resolve`, `bks.idempotency.check`, `bks.spt.exec` e os atributos da regra 68.
- **Cenário 50**, unitário, com os dublês: os spans da nota, com idempotência, e da leitura da nota, sem
  idempotência e com três `bks.spt.exec`; os atributos de cada `bks.spt.exec`; o evento `bks.error` por
  erro, com a sentinela fora de todo atributo e evento; e nenhuma `Activity` sem ouvinte.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/Diagnostics/ExecutionTelemetryTests.cs` — criar

## Critério de aceite

O cenário 50 falha porque os spans internos não existem, e a guarda de superfície aprovada falha pelas
constantes ausentes.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste, em vermelho: 50
- [ ] Os testes que já existiam seguem verdes, salvo a guarda que lê a lista alterada
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo
