---
relacionada: [ADR-044, ADR-053]
---
# Task — TASK-145: Testar a superfície das etapas, da avaliação e os códigos novos

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — superfície pública
**Agente:** testador
**Dependências:** TASK-144
**Status:** Concluída em 2026-12-11

---

## Contexto

Os testes das TASKs seguintes referenciam as duas bases, a decisão da pendente, o registro, o modo e os códigos. Este passo fixa a forma pública antes do comportamento. Regras 5, 7 a 9, 29, 33, 37 e 43.

## Instrução

- Teste de superfície com `BksValidationStep<TIn>`, `BksPostProcessingStep<TEnvelope, TOut>`, `BksPendingDecision<TOut>` com construtor `internal`, `Validation<T>()`, `PostProcessing<T>(bool critical)`, `IBksSession.EvaluateAsync<TIn>` devolvendo `BksResult<bool>` e `BksExecutionMode.Evaluate`.
- As constantes `PendingDecisionNotAllowed` (`40014`, `Contract`) e `CriticalPostProcessingFailed` (`50205`, `Infrastructure`) em `BksErrorCodes`, conferidas pela lista de códigos e pela guarda de número solto.
- A composição recusa com `BksCompositionException`, nomeando o código, a validação registrada duas vezes e o pós-processamento registrado duas vezes.
- A lista aprovada em `PublicApi/` ganha os membros novos; o teste de superfície aprovada passa a falhar até a TASK-146.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/PublicApi/StepsSurfaceTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt — modificar
- app/dotnet/tests/Bks.Engine.Tests/Hosting/AddBksTransactionTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sessions/Results/ — o teste da lista de códigos

## Critério de aceite

Os testes novos falham por falta dos tipos e das constantes; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 3 e 26
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Primeira tentativa. Os testes conferem a forma pública por reflexão, para a suíte compilar antes de os tipos
existirem.

- `PublicApi/StepsSurfaceTests.cs`: as duas bases públicas abstratas, com o gancho `protected abstract` e a
  assinatura de cada uma; a restrição do envelope no pós-processamento; `BksPendingDecision<TOut>` selado,
  sem construtor público, com os dois métodos; `Validation<T>()` e `PostProcessing<T>(bool critical)`, sem
  padrão na criticidade e com a restrição do tipo da etapa, que é o que impede registrar a validação de
  outro `TIn`; `EvaluateAsync` devolvendo `BksResult<bool>`; e `BksExecutionMode.Evaluate` com o valor 5.
- `Hosting/StepRegistrationTests.cs`: a validação e o pós-processamento registrados duas vezes recusam com
  `BksCompositionException` nomeando o código, e uma de cada compõe. Os tipos de etapa são gerados em tempo
  de execução, derivando das bases, porque elas ainda não existem para o compilador.
- `BksErrorCodesTests.cs` ganhou `PendingDecisionNotAllowed` (`40014`) e `CriticalPostProcessingFailed`
  (`50205`) na lista de constantes; `PendingSurfaceTests.cs` passou a esperar o modo `Evaluate` (reescrito).
- A lista aprovada em `PublicApi/` ganhou os 15 membros novos.

Desvios dos arquivos listados:

- Os testes de registro foram para um arquivo próprio, `StepRegistrationTests.cs`, e não para o
  `AddBksTransactionTests.cs`, porque precisam gerar os tipos de etapa e reusam só os tipos da nota de lá.
- As fábricas dos dois erros não entraram no `BksErrorCodesTests.cs`: elas não existem para o compilador e
  entram com a TASK-146, junto das constantes.

- build: `dotnet build --no-incremental` com `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 907 · falhou: 15 · concluído com êxito: 892 · ignorados: 0`. Os 15 são os previstos: 7 da
  superfície das etapas, 3 do registro, 3 das constantes (a lista exata e os dois valores), o modo reescrito
  e o teste da lista aprovada, todos falhando pela ausência dos tipos e das constantes. A suíte rodou com
  `DOCKER_HOST=npipe://./pipe/dockerDesktopLinuxEngine`.
