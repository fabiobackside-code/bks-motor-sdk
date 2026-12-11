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
**Status:** Concluída em 2026-12-11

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 4 a 7
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na terceira tentativa. Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte em
`total: 964 · falhou: 0 · concluído com êxito: 964 · ignorados: 0`, em duas rodadas seguidas. Os 10 vermelhos da
TASK-153 passaram.

- A etapa `[50]` é o tipo interno `PostProcessing`, com o span `step.50`. O núcleo a chama ao fim do executor, depois
  de fechar o span da etapa 40, em toda rota que chegou ao executor, menos a avaliação; a decisão da pendente a chama
  ao fim da decisão. Como roda depois de o executor responder, ela não entra no caminho até o runner.
- O registro do código ganhou a visão só pela saída, que converte o envelope ao tipo do pós, como já fazia com o
  executor.
- O crítico roda na sessão. Com o executor em falha, a resposta é a coleção do executor seguida da do pós; com o
  executor em sucesso, por ora, a coleção do pós seguida de `50205`, sem desfazer.
- O não crítico roda em segundo plano, num escopo aberto pela fábrica de escopos e descartado no fim. A sessão monta a
  abertura e entrega ao pipeline o escopo desacoplado, porque `Internal/Pipeline/` não referencia a injeção de
  dependência. A falha, a exceção e a falha de abertura do escopo ficam só no span. O `decision` recusa com `40014`.
- A exceção do pós vira `50002` e marca o span.
- O descarte da etapa passou a valer uma vez, para o núcleo poder fechar o span da etapa 40 antes do pós.

A descrição do pós no `ARCHITECTURE.md` e no README fica para a TASK-158.

