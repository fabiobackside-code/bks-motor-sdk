---
relacionada: [ADR-053, ADR-054, ADR-055, ADR-057]
---
# Task — TASK-092: Compensar a exceção e causar o cancelamento com `50203`

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — `CancelAsync`
**Agente:** implementador
**Dependências:** TASK-091
**Status:** Pendente

---

## Contexto

Regras 85 e 86 da especificação de feature (FEAT). Hoje o `BksTransactionalExecutor.RunAsync` só captura o cancelamento da chamada, e a causa do cancelamento é o `Reportable()` do `CompleteExecution`, o `Business` padrão.

## Instrução

- Na base, capturar a exceção que não é cancelamento quando `ShouldCompensate` vale, compensar com o `50002` da fábrica e devolver a falha com o par reportável, concluindo a chave com o `50002`.
- Trocar a causa do cancelamento da chamada pelo `50203` de uma fábrica nova em `TransactionErrors`, com a mensagem da regra 86, independente de `DefaultFailureCode`.
- Não mudar o esquema: o código chega ao log pelo `ToCancelMessage` padrão, no `info_cancel.input.error`.
- Manter cada método da base e do `ActionGateway` com 30 linhas ou menos.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionalExecutor.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionGateway.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionErrors.cs — modificar

## Critério de aceite

Os cenários 67 a 69 e as bordas `E21` a `E23` passam, e o caso do `50203` do cenário 75 também. A suíte segue verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 67, 68, 69 e o `50203` do 75; bordas `E21`, `E22` e `E23`
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
