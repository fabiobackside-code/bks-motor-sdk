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
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4. O `SchemaReader` guarda um
`Lazy<Task<JsonSchema>>` por texto: a leitura roda uma vez, e o token da chamada só interrompe a espera, pelo
`WaitAsync`. A exceção do leitor marca `bks.exception.type` no span e devolve nulo, que segue `50102`.
`IContractMatcher.MatchAsync`, `MessageContract.CheckAsync` e `CheckOutputAsync` passaram a assíncronos, até o
`CompleteExecution` e o `ActionGateway`. Os 46 `await` levam `ConfigureAwait(false)`; os `await using` do runner
viraram declaração e descarte configurado, e o `CommandDefinition` do leitor do catálogo foi para uma variável
local, porque o detector corta o comando no `{` do objeto anônimo. Ajustados também o `CountingMatcher` e o
teste de `ActionMessageTests` que chamava o `Check`. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 581 · falhou: 0 · ignorados: 0`, com o Docker no ar.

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 78, 79 e 80; borda `E27`
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
