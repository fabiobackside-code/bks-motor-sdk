---
relacionada: [ADR-053]
---
# Task — TASK-096: Tornar a leitura do schema assíncrona e pôr `ConfigureAwait(false)`

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — leitura do schema
**Agente:** implementador
**Dependências:** TASK-095
**Status:** Pendente

---

## Contexto

Regras 93 a 95 da especificação de feature (FEAT). A régua do backlog vale: sem perda de desempenho e sem abstração nova.

## Instrução

- Tornar o `SchemaReader` assíncrono, com o token, mantendo o cache por texto do schema, de modo que cada texto seja lido uma vez também sob concorrência.
- Passar a `async` o batimento e a validação do contrato e a porta interna do batimento, com o dublê `CountingMatcher` ajustado; propagar até o `CompleteExecution` e o `ActionGateway`.
- Marcar o tipo da exceção do leitor no span, pelo `TransactionTelemetry.TagException` que já existe, e seguir com `50102`.
- Pôr `ConfigureAwait(false)` nos 46 `await` de `src/Bks.Engine/`, `await using` inclusive.
- Tirar o `in` de `ITransactionBinding<TIn, TOut>`.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Internal/Contract/SchemaReader.cs, ContractMatcher.cs, MessageContract.cs, TransactionRegistration.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs e ActionGateway.cs — modificar
- todo arquivo de `src/Bks.Engine/` com `await` — modificar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Contract/ContractMatchTests.cs — modificar, no dublê

## Critério de aceite

Os cenários 78, 79 e 80 e a borda `E27` passam. A suíte segue verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 78, 79 e 80; borda `E27`
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
