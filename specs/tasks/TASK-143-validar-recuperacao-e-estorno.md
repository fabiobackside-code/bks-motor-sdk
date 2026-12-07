---
relacionada: [ADR-003, ADR-049]
---
# Task — TASK-143: Validar a 4c-2 de ponta a ponta

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Validação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — entrega
**Agente:** testador
**Dependências:** TASK-142
**Status:** Concluída em 2026-12-07, na primeira tentativa do LOOP-4

---

## Contexto

O fechamento da 4c-2: build sem cache, suíte inteira e status dos documentos. Critérios `CA-25` e `CA-26`.

## Instrução

- `dotnet build --no-incremental` e `dotnet test` na solução; colar as duas linhas de resumo.
- Conferir cada critério `CA-01` a `CA-26` contra o cenário que o cobre, pela rastreabilidade da especificação de teste.
- Marcar como concluídos a especificação de feature, a de teste e o índice, com a data, o build e os testes.

## Arquivos a criar ou modificar

- specs/features/FEAT-recuperacao-estorno.md — Status
- specs/tests/TEST-recuperacao-estorno.md — Status
- specs/tasks/INDEX-recuperacao-estorno.md — Status

## Critério de aceite

Build com `0 Aviso(s) · 0 Erro(s)`; suíte verde, com os 786 testes anteriores passando, menos os
reescritos pela regra 43 e os ajustados pela regra 45; os 26 critérios conferidos.

## Definição de pronto

- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 25
- [x] FEAT, TEST e índice com o Status de concluído
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- `dotnet build app/dotnet --no-incremental`: `0 Aviso(s)` e `0 Erro(s)`
- `dotnet test`: `total: 897 · falhou: 0 · concluído com êxito: 897 · ignorados: 0`

Os 786 testes anteriores seguem verdes. Conferência pelo `git diff` de `bbf22db` (antes da TASK-130) até o
`HEAD`, em `app/dotnet/tests/`: nenhum método de teste foi removido e nenhum atributo `[Fact]` ou `[Theory]`
saiu; 70 entraram. Dois métodos foram renomeados pela regra 45 (`ExecutionMode_HasThePendingAndReverseModes_WithCompleteAtZero`
e `Scripts_ApplyInOrder_AndTheCatalogHasTheEightRowsOfTheTable`) e os testes da 4c-1 passaram a usar
`BksTransactionKey` e `OperationRequiresLog`, pela regra 43. Os 111 casos a mais (897 menos 786) são os cenários
novos, com as linhas de cada `[Theory]` contadas à parte.

| CA | Cenário | Teste (em `app/dotnet/tests/Bks.Engine.Tests/`) | Situação |
|---|---|---|---|
| `CA-01` | 1 | `Internal/Pipeline/RecoveryTests.cs`: `PendingTransaction_IsExecuted_WithTheHeaderTheRecordAndTheTrail` | IMPLEMENTADO |
| `CA-02` | 2 | `RecoveryTests.cs`: `LogLine_DecidesTheStatusTheReversalAndTheActions` (confirmed, cancelled, reversed, reversed-by-hand) | IMPLEMENTADO |
| `CA-03` | 3 | `RecoveryTests.cs`: `CancelThatFailed_AsTheLastStep_IsCompensationFailed`; a chave intacta em `CompensationTests.cs`: `FailingCancel_Returns50204AfterTheCause_AndLeavesTheKeyPending` | IMPLEMENTADO |
| `CA-04` | 4 | `RecoveryTests.cs`: `KeyWithoutLogLine_DecidesTheStatusByTheKeyAndTheTimeout`, `PendingRecoveredByTheKey_IsTheSameStateAsByTheNsu` | IMPLEMENTADO |
| `CA-05` | 5 | `RecoveryTests.cs`: `LogLineWithoutKey_HasNoSteps_AndIsAppraisedByTheLogAlone` | IMPLEMENTADO |
| `CA-06` | 6 | `RecoveryTests.cs`: `TransactionNotFound_Refuses60706_WithoutSayingWhy`, `KeyNotFound_Refuses60706_WithTheWordKey_NeverTheValue` | IMPLEMENTADO |
| `CA-07` | 7 | `RecoveryTests.cs`: `SessionWithoutAuthorization_IsRefusedAsTheExecutionWouldRefuse`, `CodeWithoutLog_Refuses40011_BeforeReading` | IMPLEMENTADO |
| `CA-08` | 8 | `RecoveryTests.cs`: `Recovery_WritesNothing_AndNeverCallsTheSpt_NorLeaksTheRecord` | IMPLEMENTADO |
| `CA-09` | 9 | `RecoveryTests.cs`: `KeyOfTheExecution_RecordsTheUserAndTheDeviceOfTheSession`; `Sql/IdempotencyRoutineTests.cs`: `SpxIdempotency_RecordsWhoOpenedTheKey_AndLaterWritesDoNotChangeIt` | IMPLEMENTADO |
| `CA-10` | 10 | `Internal/Pipeline/CloseUnknownTests.cs`: `AgedOrphanKey_IsClosedAsCancelled_With60708_AndTheResendRefuses` | IMPLEMENTADO |
| `CA-11` | 11 | `CloseUnknownTests.cs`: `AnotherHeader_IsRefused_NamingTheField_AndTheKeyStaysInProgress` (o canal recusa com `60706`, como o cenário prevê) | IMPLEMENTADO |
| `CA-12` | 12 | `CloseUnknownTests.cs`: `AnyStateButTheUnknownExecution_Refuses60707_NamingTheState_ChangingNothing` | IMPLEMENTADO |
| `CA-13` | 13 | `CloseUnknownTests.cs`: `LateSpt_AfterTheClosing_Refuses60708_AndWritesNoLine`, `LateSpt_WithTheKeyInProgress_InsertsTheLine_AsToday`; `Sql/SptTemplateTests.cs`: `Execute_WithAKeyAlreadyClosed_Refuses60708_AndWritesNothing` | IMPLEMENTADO |
| `CA-14` | 14 | `Internal/Pipeline/ReversalTests.cs`: `ConfirmedNote_IsReversed_TheOriginalIsMarked_AndTheContextCarriesTheOriginal`; a saída do estorno em `Sql/SamplePaymentReversalTests.cs`: `PaymentFlow_RecoversThePending_ReversesTheConfirmed_RefusesTheSecondReversal_AndRecoversTheReversed` | IMPLEMENTADO |
| `CA-15` | 15 | `ReversalTests.cs`: `RefusedOriginal_FailsBeforeTheSpt_WithoutWritingTheKey` (seis casos) | IMPLEMENTADO |
| `CA-16` | 16 | `ReversalTests.cs`: `RouteAndLink_AreRefused_AsContract_WithoutCallingTheSpt` (quatro casos) | IMPLEMENTADO |
| `CA-17` | 17 | `Hosting/AddBksTransactionTests.cs`: `WrongReversalLink_ThrowsCompositionException_NamingTheReversalCode`, `TwoReversalCodes_LinkedToTheSameOriginal_Compose` | IMPLEMENTADO |
| `CA-18` | 18 | `ReversalTests.cs`: `ReversalThatFailsAfterTheExecute_IsCompensated_AndTheOriginalCanBeReversedAgain` | IMPLEMENTADO |
| `CA-19` | 19 | `ReversalTests.cs`: `NoteWithoutKey_IsReversedByItsNumber` | IMPLEMENTADO |
| `CA-20` | 20 | `ReversalTests.cs`: `OriginalReversedBetweenTheCheckAndTheSpt_IsRefusedByTheSpt_WithoutALine` (origem `SqlBusiness`, a da regra de negócio da `spt`) | IMPLEMENTADO |
| `CA-21` | 21 | `Sql/InstallationTests.cs`: `Install_CreatesTheObject`, `Install_GivesTheKeyTheOwnerColumns_AsCommentedText`, `Install_RecoveryReadsTheKeyOwnerAndAge_AndTheSpxIdempotencyTakesThem`; `Sql/RecoveryTests.cs`; `Sql/SampleReversalTests.cs`: `Reversal_MarksTheOriginal_AndItsCancelUndoesTheMark` (lê o NSU do `p_context`) | IMPLEMENTADO |
| `CA-22` | 22 | `Architecture/ExecutionPathTests.cs`: `FromTheRecoveryRoutesToTheLogReader_AtMostSevenEngineMethods`, `FromTheClosingRouteToTheKeyStore_AtMostSevenEngineMethods`, `FromTheReversalRouteToTheRunner_AtMostSevenEngineMethods`; `RecoveryTests.cs`: `Recovery_IsAnInternalTypeOfItsOwnInThePipeline` | IMPLEMENTADO |
| `CA-23` | 23 | `Architecture/ApprovedSurfaceTests.cs` contra `PublicApi/Bks.Engine.publicapi.txt`; `PublicApi/RecoverySurfaceTests.cs`; `PublicApi/PendingSurfaceTests.cs`; nenhum `BksPendingKey` nem `PendingModeRequiresLog` resta em `tests/` | IMPLEMENTADO |
| `CA-24` | 24 | `Sql/SamplePaymentReversalTests.cs`: `PaymentFlow_RecoversThePending_ReversesTheConfirmed_RefusesTheSecondReversal_AndRecoversTheReversed`; inspeção do `Bks.Engine.Sample.Api.http` (linhas 204 a 265) e do README do exemplo (seção "A recuperação e o estorno") | IMPLEMENTADO |
| `CA-25` | 25 | build e suíte desta TASK | IMPLEMENTADO |
| `CA-26` | 25 | inspeção: `app/dotnet/README.md`, `app/dotnet/ARCHITECTURE.md`, `app/sql/README.md` e o README do exemplo descrevem a recuperação, o encerramento, o estorno, a limitação da linha sem chave e os códigos; `CommentBudgetTests` verde na suíte | IMPLEMENTADO |

Os 26 critérios: 26 IMPLEMENTADO, 0 PARCIAL, 0 NÃO IMPLEMENTADO. A FEAT, o TEST e o índice passaram a
concluídos.
