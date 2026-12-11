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
**Status:** Concluída em 2026-12-11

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 3 e 26
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na terceira tentativa. Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte com `DOCKER_HOST` no pipe do
Docker Desktop em `total: 909 · falhou: 0 · concluído com êxito: 909 · ignorados: 0`. Os 15 vermelhos da TASK-145
passaram, e os testes que já existiam seguem verdes.

- As duas bases têm construtor `protected` e um método interno que chama o gancho, por onde o pipeline as conduz. O
  span `step.10` e o `step.50` entram com o comportamento, nas TASKs 152 e 154, junto com as constantes de nome de
  span, para não mexer na superfície de diagnóstico antes da hora.
- O registro guarda a validação, o pós-processamento e a criticidade num registro interno de etapas, e põe as duas
  etapas no escopo da sessão, como o executor.
- As fábricas dos dois erros novos entraram no teste de códigos, com a mensagem do `50205` igual à do TEST.
- O `VOCABULARIO.md` ganhou a decisão da pendente, as duas bases como entregues e a avaliação no modo de execução. A
  tabela de códigos do `ARCHITECTURE.md` e o `README.md` ficam com a TASK-158, como o índice prevê.
- As tentativas estão em `sessions/2026-12-11-loop.md`.
