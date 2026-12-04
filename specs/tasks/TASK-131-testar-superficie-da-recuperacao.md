---
relacionada: [ADR-049, ADR-051]
---
# Task — TASK-131: Testar a superfície da recuperação e do estorno e os códigos novos

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — superfície
**Agente:** testador
**Dependências:** TASK-130
**Status:** Pendente

---

## Contexto

A superfície pública da 4c-2 vem antes do comportamento, porque os testes seguintes a referenciam.
Regras 6 a 9, 15, 26, 32 e 39 da especificação de feature.

## Instrução

- `BksTransactionState`: `sealed record` com `TransactionSeqLogId` (`long?`), `TransactionCode`, `Status`,
  `Header`, `CreatedAt`, `CompletedAt`, `ReferenceDate`, `ReversalTransactionId`, `ReversalOf`,
  `Recorded` (`BksRecordedExecution?`), `Steps` e `AllowedActions` como `IReadOnlyList<>`.
- `BksExecutionHeader`: `sealed record` com `UserId`, `DeviceId`, `ApproverId`, `Channel` e
  `IdempotencyKey`, sem propriedade de credencial.
- `BksTransactionStep`: `sealed record` com `Action`, `KeyStatus`, `Code`, `Message` e `At`.
- `BksStatus` com os oito estados e `BksAllowedAction` com `Confirm`, `Cancel`, `Reverse` e `Close`.
- `BksExecutionMode.Reverse`, `BksTransactionContext.ReversalOf` (`long?`) e
  `BksTransactionBuilder.Reverses(code)`, que recusa código nulo ou em branco com `ArgumentException`.
- As cinco constantes em `BksErrorCodes`, com os números da tabela de erros, e a guarda de número solto.
- A lista aprovada em `PublicApi/` com os itens acima, sem as rotas, que entram nas TASKs 136, 138 e 140.
- O vermelho previsto é o de compilação, isolado num arquivo novo de testes.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/PublicApi/RecoverySurfaceTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Sessions/BksErrorCodesTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt — modificar

## Critério de aceite

Os testes novos falham só por compilação ou por tipo ausente; o resto da suíte segue verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 23
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
