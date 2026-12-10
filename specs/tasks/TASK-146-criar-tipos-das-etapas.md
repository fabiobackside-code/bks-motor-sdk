---
relacionada: [ADR-044, ADR-053]
---
# Task — TASK-146: Criar as bases, a decisão, o registro, o modo e as constantes

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — superfície pública
**Agente:** implementador
**Dependências:** TASK-145
**Status:** Pendente

---

## Contexto

A forma pública da TASK-145, sem comportamento no pipeline. As bases derivam da base interna de etapa. Regras 5, 7 a 9, 29, 33, 37, 43 e 44.

## Instrução

- As duas bases públicas, abstratas, derivando da base interna de etapa, com o método abstrato de cada uma.
- `BksPendingDecision<TOut>`, `sealed`, com construtor `internal`; os dois métodos devolvem a recusa `40014` até a TASK-156.
- `Validation<T>()` e `PostProcessing<T>(bool critical)` no builder, guardados no registro da transação; registrar duas vezes recusa na subida.
- `EvaluateAsync` na interface e na sessão, devolvendo por ora a recusa de código não registrado ou `50002`, sem chamar a `spt`; o comportamento vem na TASK-152.
- `BksExecutionMode.Evaluate` e as duas constantes, na tabela de códigos e no `VOCABULARIO.md`.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksValidationStep.cs — criar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksPostProcessingStep.cs — criar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksPendingDecision.cs — criar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksExecutionMode.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/IBksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Hosting/BksTransactionBuilder.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Contract/TransactionRegistration.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Results/BksErrorCodes.cs — modificar
- docs/canonical/VOCABULARIO.md — modificar

## Critério de aceite

Os testes da TASK-145 passam; a suíte inteira fica verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 3 e 26
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
