---
relacionada: [ADR-029, ADR-039]
---
# Task — TASK-150: Fazer a falha depois da `spt` não mudar o resultado

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — executor
**Agente:** implementador
**Dependências:** TASK-149
**Status:** Pendente

---

## Contexto

A correção da TASK-149, na base do executor e no gateway das actions. Regras 39 a 41.

## Instrução

- Depois de a `spt` do `Confirm` devolver sucesso, a falha, a exceção e o cancelamento do corpo da ação vão ao span, e a base devolve a saída da `spt`; a guarda de compensação passa a olhar se a `spt` confirmou, não o que o corpo devolveu.
- Depois de a `spt` do `Cancel` cancelar, a resposta é a falha que motivou a compensação.
- A saída fora do `output_schema` depois do `Confirm` segue com `50107`, sem compensar.
- Nenhum método passa de 30 linhas.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionalExecutor.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionGateway.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionCall.cs — modificar

## Critério de aceite

Os testes da TASK-149 passam; a suíte inteira fica verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 23 e 24
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
