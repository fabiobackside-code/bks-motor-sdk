---
relacionada: [ADR-026, ADR-030, ADR-042]
---
# Task — TASK-155: Testar o estorno automático e a decisão pelo pós-processamento

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — pipeline
**Agente:** testador
**Dependências:** TASK-154
**Status:** Concluída em 2026-12-11

---

## Contexto

O crítico que falha com o executor em sucesso desfaz a confirmada pelo `Cancel` com `Confirmed`, ou cancela a pendente com `Executed`. O crítico do pendente pode decidir a pendente uma vez. Regras 17 a 32.

## Instrução

- No `ExecuteAsync`: resposta com o erro do pós e `50205`, linha `C` com marca e sem referência, recuperação `Reversed`; repetir com o pós que lança.
- O reenvio da chave devolve os dois erros, sem `spt` e sem pós; a trilha termina com o passo `Cancel` e `50205`; o `info_cancel` guarda os dois erros.
- A `spt` recebe `Confirmed` e `Reversed`, e o ramo `Confirmed` roda; no pagamento, o saldo volta.
- Nas decisões: a confirmação desfeita como no `ExecuteAsync`; o cancelamento devolve `60705` seguido do erro do pós, sem outra `spt`.
- No pendente: o crítico que falha cancela a pendente com `Executed`; no estorno, o desfazer devolve a original a `Confirmed` e aceita novo estorno; o desfazer que falha acrescenta `50204` e leva a `CompensationFailed`.
- A decisão pelo `decision`: confirma e cancela a pendente; recusa com `40014` no modo completo, com o executor em falha e na segunda chamada; decidir e depois falhar leva ao estorno automático.
- O cancelamento do token durante o crítico, depois da confirmação, desfaz com token vivo e repassa a exceção; o código sem log desfaz sem o bit de registro.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/AutomaticReversalTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PostProcessingDecisionTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs — modificar

## Critério de aceite

Os testes novos falham por falta do comportamento; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 8 a 14 e 16 a 18, e as bordas `B4`, `B5` e `B6`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na primeira tentativa. Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte em
`total: 981 · falhou: 15 · concluído com êxito: 966 · ignorados: 0`, os 15 vermelhos previstos, e os 964 que já
existiam seguem verdes.

- `AutomaticReversalTests`, 9 vermelhos: o crítico que falha, devolvendo erro ou lançando, deixa a linha em `C` sem
  marca; o reenvio devolve sucesso; o `Cancel` com `Confirmed` e `Reversed` não chega à `spt`; o pendente não cancela;
  o estorno não é desfeito; o desfazer que falha não acrescenta `50204`; o token cancelado não desfaz; o código sem
  log não manda `Cancel`.
- `PostProcessingDecisionTests`, 6 vermelhos: a confirmação posterior não desfaz; o cancelamento posterior devolve
  `62902` com `50205` em vez de `60705` com `62902`; o `decision` recusa sempre com `40014`, e a confirmação, o
  cancelamento, a segunda chamada e o decidir e falhar não acontecem.
- Já passam, como guarda para a TASK-156, os dois casos da decisão fora do lugar que não dependem do `decision` decidir:
  o modo completo e o executor em falha.
- O roteiro do pós ganhou confirmar em silêncio, confirmar duas vezes, confirmar e recusar, cancelar com `62904` e
  cancelar o token; o pós programável passou a valer para qualquer envelope com a saída da nota. O envelope e o
  executor do estorno da nota saíram dos testes da validação para o kit.

Desvios:

- O pagamento do cenário 10 não tem caminho de ponta a ponta no motor; o saldo que volta já está coberto pelo teste do
  SQL do pagamento da TASK-147. Aqui o cenário confere os estados que chegam à `spt` e a nota desfeita.
- A borda do código sem log é teste de unidade com runner falso: toda `spt` do template recusa gravar sem log com
  `50600`.
- O desfazer que falha usa um executor cujo `Cancel` recusa sem chamar a `spt`, porque a `spt` de teste que recusa o
  `Cancel` recusa também o `Confirm`.
- O cancelamento posterior espera `60705` seguido do erro do pós, como o cenário 11. Hoje essa decisão responde com
  sucesso, e a TASK-156 precisa montar a resposta a partir da causa do cancelamento.

