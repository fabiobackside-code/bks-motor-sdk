---
relacionada: [ADR-004, ADR-024]
---
# Task — TASK-153: Testar o pós-processamento não crítico e o crítico sem desfazer

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — pipeline
**Agente:** testador
**Dependências:** TASK-152
**Status:** Concluída em 2026-12-11

---

## Contexto

O pós-processamento roda sempre que o executor foi chamado. O não crítico não segura a resposta e tem escopo próprio; o crítico roda antes da resposta. Regras 4, 8 a 16 e 32.

## Instrução

- O pós de teste no kit, programável: sucesso, `62902`, exceção, espera de sinal, registro do `outcome` e do escopo, chamada ao `decision`.
- O não crítico: a resposta volta antes do sinal; o escopo próprio resolve um serviço `Scoped` depois do descarte da sessão; a falha e a exceção marcam o span `step.50` e não mudam a resposta, a chave nem o log; o `decision` recusa com `40014`.
- O crítico: termina antes da resposta e recebe o `outcome` com o NSU (número sequencial único); com o executor em falha, a resposta é a coleção do executor seguida da do pós, sem `50205`.
- O pós não roda no reenvio pela chave nem na recusa `40010`; no pendente sem decisão, a pendente segue aguardando.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PostProcessingTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PipelineTestKit.cs — modificar

## Critério de aceite

Os testes novos falham por falta do comportamento; os demais seguem verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 4 a 7, e as bordas `B1`, `B2` e `B3`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto e os reescritos
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na primeira tentativa. Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte em
`total: 964 · falhou: 10 · concluído com êxito: 954 · ignorados: 0`, os 10 vermelhos previstos, e os 953 que já
existiam seguem verdes.

- O kit ganhou o pós-processamento programável da nota: sucesso, `62902`, exceção ou chamada ao `decision`, com
  espera opcional de um sinal. Ele registra o `outcome`, o resultado da decisão e o serviço `Scoped` que resolve
  depois do sinal, e conta as execuções.
- Os cinco casos do não crítico esperam o fim do pós e estouram o prazo; o crítico não terminou antes da resposta; a
  falha do crítico depois do executor que falha não aparece; o pendente sem decisão e o reenvio da chave esperam uma
  execução do pós e veem zero.
- A borda da chave em andamento, `40010`, já passa, porque confere que o pós não roda; fica como guarda para a
  TASK-154.

Desvio: a lista de spans do kit passou a ser uma fila concorrente. O pós não crítico fecha o span em outra thread, e
a lista comum, escrita por duas threads, é a causa provável do vermelho intermitente do teste do leitor de schema
visto na TASK-148.

