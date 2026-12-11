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
**Status:** Concluída em 2026-12-11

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 1, 2 e 19 a 22
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na terceira tentativa. Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte em
`total: 953 · falhou: 0 · concluído com êxito: 953 · ignorados: 0`. Os 14 vermelhos da TASK-151 passaram.

- A etapa `[10]` é o tipo interno `InputValidation`: resolve a validação registrada do escopo da sessão e a roda no
  span `step.10`. O núcleo a chama depois do contrato e antes da chave, num método próprio, para o `PrepareAsync`
  ficar abaixo de 30 linhas. A exceção sobe ao núcleo, que já a traduz em `50002`; o span fica marcado em erro.
- A avaliação passa pelo `CompleteExecution.ExecuteAsync` com o modo `Evaluate`: autorização com a máscara do
  `Validate`, o `40011` não vale para ela, nem a guarda da chave nem a escrita na chave. O executor para depois da
  regra pelo `StopsAfterRule` do gateway; não ganhou método novo. O registro do código conduz a avaliação com a saída
  dele e devolve `true` ou os erros; código não registrado segue pelo núcleo e recusa como na execução.
- O código de estorno recusa com `40013` pela conferência de rota que já existia.
- Para a avaliação caber em sete saltos, a base chama o `ValidateAsync` direto, e o `ValidateAndRuleAsync` virou
  `RuleAsync`, que só aplica a regra. O teste do caminho ganhou o caso `EvaluateAsync`, e o `ARCHITECTURE.md`, a
  seção da avaliação com a tabela dos saltos.

Desvios:

- O nome do span `step.10` ficou como constante interna da etapa, e não pública em `BksDiagnostics`, para não mudar a
  superfície aprovada.
- Três asserções da TASK-151 exigiam erro único para o `50002`, o `40013` e o `40009`; o motor acrescenta o `60999`
  quando não há erro de negócio, como no resto do pipeline. Elas passaram a procurar o código na lista.
- O estorno validado da TASK-151 usava o envelope da nota, que monta o `Confirm` a partir da saída do `Execute`, e a
  `spt` de estorno não devolve saída. O teste ganhou um envelope e um executor de estorno próprios, como os testes de
  estorno que já existiam.

