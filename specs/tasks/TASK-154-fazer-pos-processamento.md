---
relacionada: [ADR-004, ADR-024]
---
# Task — TASK-154: Fazer o pós-processamento crítico e não crítico

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — pipeline
**Agente:** implementador
**Dependências:** TASK-153
**Status:** Pendente

---

## Contexto

O pós-processamento entra depois do executor, em todas as rotas que executam e nas decisões. O desfazer vem na TASK-156. Regras 4, 8 a 16, 32 e 44.

## Instrução

- O núcleo chama o pós-processamento depois do executor sempre que o executor foi chamado, na base interna de etapa, com o span `step.50`.
- O não crítico abre um escopo pelo `IServiceScopeFactory`, resolve o tipo nele, roda em segundo plano e descarta o escopo; a falha e a exceção ficam no span. O `decision` dele recusa com `40014`.
- O crítico roda na sessão, antes da resposta; com o executor em falha, a resposta acrescenta a coleção do pós à do executor.
- A falha do crítico com o executor em sucesso devolve por ora a coleção do pós seguida de `50205`, sem desfazer: o desfazer é da TASK-156.
- Cada rota fica com sete saltos ou menos, e nenhum método passa de 30 linhas.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Internal/Pipeline/ — um tipo interno do pós-processamento
- app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/DecisionExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs — modificar, se o registro pedir

## Critério de aceite

Os testes da TASK-153 passam; a suíte inteira fica verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 4 a 7
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
