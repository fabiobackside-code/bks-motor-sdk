---
relacionada: [ADR-039, ADR-042, ADR-043]
---
# Task — TASK-151: Testar a validação da entrada e a avaliação

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — pipeline
**Agente:** testador
**Dependências:** TASK-150
**Status:** Concluída em 2026-12-11

---

## Contexto

A validação roda depois do contrato e antes da guarda da chave, em três rotas. A avaliação para depois da regra e não grava nada. Regras 1 a 7 e 33 a 38.

## Instrução

- A validação de teste no kit: recusa `"invalido"` com `62901`, lança com `"lanca"`.
- A recusa da validação no `ExecuteAsync`, no `ExecutePendingAsync` e no `ReverseAsync`, sem `spt` e com o retrato do banco igual; a exceção vira `50002` e marca o span `step.10`.
- A avaliação aceita devolve `true`, a `spt` recebe só a máscara `1`, e nada é gravado; o pós-processamento não roda.
- A tabela do cenário 20: avaliação e execução recusam com os mesmos códigos, inclusive com `rule_in_spt`.
- A mesma chave executa depois da avaliação como primeira vez; a autorização recebe a máscara `1`; a avaliação de código de estorno recusa com `40013`; o uso concorrente recusa com `40009`.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/ValidationStepTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/EvaluationTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs — modificar

## Critério de aceite

Os testes novos falham por falta do comportamento; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 1, 2 e 19 a 22, e a borda `B7`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na primeira tentativa. Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte em
`total: 952 · falhou: 14 · concluído com êxito: 938 · ignorados: 0`, os 14 vermelhos previstos, e os 938 que já
existiam seguem verdes.

- Validação, 4 vermelhos: a recusa de `"invalido"` passa direto nas rotas de execução e de pendente, porque a
  validação ainda não roda; no estorno, a `spt` é chamada e a resposta traz `50002` e `60999`; a exceção de
  `"lanca"` não aparece.
- Avaliação, 10 vermelhos: todos recebem o `50002` do esboço da sessão, inclusive a recusa por código de estorno e o
  uso concorrente da borda `B7`. Na tabela do cenário 20, a execução já recusa com os códigos esperados; só a
  avaliação falha.
- A transação com pós-processamento ganhou um código próprio, `TEST.EVAL.POST`, para a avaliação aceita e a chave
  depois da avaliação. O cenário 21 confere que o pós não roda na avaliação; a contagem de uma execução do pós
  depois dela fica para as TASKs do pós-processamento, que fazem o pós rodar.
