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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 3 e 26
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
