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
**Status:** Concluída em 2026-12-11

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 23 e 24
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na segunda tentativa. Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte em
`total: 938 · falhou: 0 · concluído com êxito: 938 · ignorados: 0`. Os 5 vermelhos da TASK-149 passaram, e o
`50107` depois do `Confirm` segue sem compensar.

- A chamada da action guarda a resposta da `spt`. O `SettleAsync` aguarda o corpo do `Confirm` ou do `Cancel`: se
  a `spt` respondeu com sucesso, a falha, a exceção e o cancelamento do corpo marcam o span corrente, o da etapa
  40, e o resultado passa a ser a resposta da `spt`. A exceção leva o tipo como tag, sem a mensagem.
- No `Cancel` da compensação, isso faz a compensação contar como feita, e a resposta fica só com a causa.
- A guarda de compensação passa a olhar só se a `spt` confirmou: depois da confirmação, nada compensa.
- A primeira tentativa passava o corpo como lambda e estourou a guarda do caminho até o runner nas rotas de
  decisão; a chamada passou a receber a tarefa já iniciada.
- As decisões da pendente seguem pelo mesmo `SettleAsync`, então a falha do corpo depois da `spt` também não muda
  o desfecho de confirmar ou cancelar a pendente.

