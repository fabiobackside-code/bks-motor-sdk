---
relacionada: [ADR-030, ADR-044]
---
# Task — TASK-159: Validar a 4d de ponta a ponta

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Validação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — critérios de aceite
**Agente:** testador
**Dependências:** TASK-158
**Status:** Concluída em 2026-12-11

---

## Contexto

Fecha a 4d conferindo cada critério de aceite contra a suíte ou a inspeção.

## Instrução

- `dotnet build` sem cache e `dotnet test`, com a saída colada.
- Para cada critério de `CA-01` a `CA-31`: implementado, parcial ou não implementado, com o teste ou a inspeção que o prova.
- Marcar a especificação de feature, a de teste e este índice como concluídos, com build e testes.

## Arquivos a criar ou modificar

- specs/features/FEAT-validacao-posprocessamento-avaliacao.md — Status
- specs/tests/TEST-validacao-posprocessamento-avaliacao.md — Status
- specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md — Status

## Critério de aceite

Build com `0 Aviso(s) · 0 Erro(s)`, suíte verde e os 31 critérios implementados.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 30, e a conferência de todos
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na primeira tentativa.

```
dotnet build --no-incremental
    0 Aviso(s)
    0 Erro(s)

dotnet test --no-build
  total: 986
  falhou: 0
  concluído com êxito: 986
  ignorados: 0
```

A API de exemplo subiu contra uma base nova em contêiner `postgres:18-alpine`, com a instalação do motor, o
`verify.sql` sem saída e o `sql/` do exemplo aplicados, e o `.http` rodou inteiro, na ordem. As respostas da 4d
foram as que o README do exemplo descreve: a avaliação de valor zero com `62106` e a de 100,00 com `true`; o pagamento
negativo com `62106`; o recibo que falha com `62107` e `50205`; a recuperação pela chave com `Reversed`, sem
`reversal_of` nem `reversal_transaction_id`; o reenvio com os mesmos dois erros; o recibo que sai com `200`. No banco,
a transação desfeita ficou `C` com `reversed_at` e sem estorno ligado, o saldo da `acc-001` fechou em 1.360,00 sem o
débito do recibo desfeito, e o log da API registrou a notificação do pagamento só com o NSU e o desfecho.

| Critério | Estado | Prova |
|---|---|---|
| `CA-01` | implementado | `ValidationStepTests.Refusal_ReturnsOnlyTheValidationError_BeforeTheSpt_AndWritesNothing`, nas três rotas |
| `CA-02` | implementado | `ValidationStepTests.ThrowingValidation_Returns50002_MarksStep10_AndCallsNoSpt` |
| `CA-03` | implementado | `StepRegistrationTests`, os dois registros duplicados; `StepsSurfaceTests`, a restrição do tipo da etapa |
| `CA-04` | implementado | `PostProcessingTests.Detached_ReturnsBeforeTheSignal_AndTheResultDoesNotChange` |
| `CA-05` | implementado | `PostProcessingTests.Detached_HasItsOwnScope_ThatOutlivesTheSession` |
| `CA-06` | implementado | `PostProcessingTests.DetachedFailure_StaysInTheSpan_AndChangesNothing`, com a recusa, a exceção e o `40014` |
| `CA-07` | implementado | `PostProcessingTests.Critical_RunsBeforeTheResponse_WithTheOutcomeAndItsId` e `CriticalFailure_AfterAFailedExecutor_FollowsTheExecutorErrors_WithoutUndoing` |
| `CA-08` | implementado | `AutomaticReversalTests.CriticalFailure_UndoesTheConfirmed_AndRecoveryReadsReversed`; `SampleApiPostProcessingTests` |
| `CA-09` | implementado | `AutomaticReversalTests.ReplayOfTheUndoneKey_ReturnsTheSameFailure_WithoutSptNorPost`; `LogRoutineTests.Cancel_OfTheConfirmed_WritesInfoCancel_KeepsCompletedAt_AndFailsTheKeyWithBothErrors` |
| `CA-10` | implementado | `AutomaticReversalTests.TheUndo_ReachesTheSpt_WithConfirmedAndReversed_AndTheNoteIsGone`; `SamplePaymentTests.CancelOfTheConfirmedPayment_ReturnsTheDebitedAmount_AndLeavesNoReservation`; o recibo de ponta a ponta |
| `CA-11` | implementado | `PostProcessingDecisionTests.CriticalFailure_OnTheLaterConfirm_UndoesTheConfirmed` e `CriticalFailure_OnTheLaterCancel_FollowsTheCancel_WithoutUndoing` |
| `CA-12` | implementado | `AutomaticReversalTests.CriticalFailure_InThePendingMode_CancelsThePending` |
| `CA-13` | implementado | `AutomaticReversalTests.CriticalFailure_OnAReversal_UndoesIt_AndTheOriginalAcceptsANewReversal` |
| `CA-14` | implementado | `AutomaticReversalTests.FailedUndo_Adds50204_AndRecoveryReadsCompensationFailed` |
| `CA-15` | implementado | `LogRoutineTests.Cancel_StageOne_MarksOnlyTheRowInTheExpectedStatus` e `Cancel_StageOne_WithAnInvalidExpectedStatus_Throws22023_AndChangesNothing`; `SptTemplateTests`, os dois casos do `Confirmed`; `IdempotencyRoutineTests`, os dois casos do `p_fail_completed` |
| `CA-16` | implementado | `PostProcessingDecisionTests.TheCritical_ConfirmsThePending_InTheSameRequest` e `TheCritical_CancelsThePending_AndTheResponseIsTheCause_EvenIfItSucceeds` |
| `CA-17` | implementado | `PostProcessingDecisionTests.TheDecision_OutOfPlace_Refuses40014_WithoutReachingTheSpt` |
| `CA-18` | implementado | `PostProcessingDecisionTests.DecidingThenFailing_UndoesTheConfirmed` |
| `CA-19` | implementado | `EvaluationTests.AcceptedEvaluation_ReturnsTrue_SendsOnlyValidate_AndWritesNothing` |
| `CA-20` | implementado | `EvaluationTests.Refusal_IsTheSameAsTheExecution`, nos cinco pontos de recusa, com a regra na `spt` sem chamar o `ApplyRuleAsync` |
| `CA-21` | implementado | `EvaluationTests.TheKey_ExecutesAfterTheEvaluation_AsItsFirstCall` |
| `CA-22` | implementado | `EvaluationTests.Evaluation_AsksTheAuthorizerForValidate` e `EvaluationOfAReversalCode_Refuses40013_WithoutTheSpt` |
| `CA-23` | implementado | `AfterSptEffectTests.FailureAfterTheConfirmSpt_ReturnsTheSptOutput_WithoutCancel_AndMarksTheSpan` |
| `CA-24` | implementado | `AfterSptEffectTests.FailureAfterTheCancelSpt_ReturnsOnlyTheCause_AndTheLineIsUndone` |
| `CA-25` | implementado | `BksEngineOptionsTests` e `AddBksEngineTests`, da TASK-144; o README do motor não cita a option |
| `CA-26` | implementado | `ApprovedSurfaceTests` contra a lista aprovada; `StepsSurfaceTests`; `BksErrorCodesTests` |
| `CA-27` | implementado | `ExecutionPathTests`, as rotas públicas com o teto de sete; `MethodLengthTests` |
| `CA-28` | implementado | `InstallationTests`; e a instalação limpa desta TASK, com o `verify.sql` sem saída |
| `CA-29` | implementado | o `.http` rodado nesta TASK contra o banco do exemplo; `SampleApiPostProcessingTests` |
| `CA-30` | implementado | a saída acima |
| `CA-31` | implementado | a inspeção da TASK-158, com a guarda de escrita em `0 achado(s) em 4 arquivo(s)` |

Observações:

- Uma rodada do `.http` com a base recriada debaixo da API no ar devolveu `50105` na primeira chamada: a conexão do
  pool apontava para a base apagada. Com a base estável, a passada foi limpa. Não é efeito da 4d.
- Seguem com o autor: medir ou não o caminho do desfazer, hoje fora do teto como a compensação, e levar `40014` e
  `50205` ao `VOCABULARIO.md` pelo `/bks:canonize`.
