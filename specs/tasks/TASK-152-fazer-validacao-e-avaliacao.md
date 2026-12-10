---
relacionada: [ADR-039, ADR-042, ADR-043]
---
# Task — TASK-152: Fazer a validação da entrada e a avaliação no núcleo de execução

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — pipeline
**Agente:** implementador
**Dependências:** TASK-151
**Status:** Pendente

---

## Contexto

A validação entra no núcleo de execução entre o contrato e a guarda da chave. A avaliação passa pelo mesmo núcleo, com o modo `Evaluate`, e para depois da regra. Regras 1 a 7, 33 a 38 e 45.

## Instrução

- O núcleo resolve a validação registrada do escopo da sessão e a roda na base interna de etapa, com o span `step.10`.
- `EvaluateAsync`: registro, uso concorrente, autorização com a máscara de `Validate`, catálogo, contexto sem chave, fábrica, contrato, validação, `Validate` da `spt` sem o bit de registro e regra. O executor não ganha método novo.
- O código de estorno na avaliação recusa com `40013`.
- Cada rota fica com sete saltos ou menos, e nenhum método passa de 30 linhas.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ExecutionRequest.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ — um tipo interno da etapa de validação, se o núcleo passar do tamanho
- app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionalExecutor.cs — modificar

## Critério de aceite

Os testes da TASK-151 passam; a suíte inteira fica verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 1, 2 e 19 a 22
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
