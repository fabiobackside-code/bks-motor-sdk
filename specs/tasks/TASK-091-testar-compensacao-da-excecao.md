---
relacionada: [ADR-053, ADR-054, ADR-055, ADR-057]
---
# Task — TASK-091: Testar a compensação da exceção e o `50203`

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — `CancelAsync`
**Agente:** implementador
**Dependências:** TASK-090
**Status:** Concluída em 2026-12-01, na primeira tentativa do LOOP-4. O kit ganhou quatro códigos com
executores que lançam, o gancho `CancelAfterExecute`, o `DefaultFailureCode` por teste e a leitura do
`info_cancel`. Build com `0 Aviso(s) · 0 Erro(s)`; testes com `total: 552 · falhou: 7 · ignorados: 0`, todos
os 7 novos ou ampliados:
- cenário 67, casos a e b, e a borda `E21`: o `Cancel` não é chamado;
- borda `E22`: o segundo erro é o `Business` padrão, e não o `50204`;
- cenário 69, a borda `E23` e o `UncertainOutcomeTests` ampliado: a causa sai como `Business` padrão
  (`60999`, ou `60777` nas options), e não `Infrastructure` `50203`.

O cenário 68 já passa: a exceção depois do commit do `Confirm` não chama o `Cancel`.

---

## Contexto

A exceção do executor entre o commit do `Execute` e o commit do `Confirm` compensa, com a causa `50002`. O cancelamento da chamada entre os dois compensa com a causa `Infrastructure` `50203`, origem `Engine`, que a chave grava e o log guarda em `info_cancel -> 'input' -> 'error' ->> 'code'`. Regras 85 e 86 da especificação de feature (FEAT).

## Instrução

- **Cenário 67:** os casos a e b, integração, com o executor que lança e a chave por caso.
- **Cenário 68:** unitário, com o runner dublê: a exceção depois da `spt` do `Confirm` não chama o `Cancel`.
- **Cenário 69:** integração, com o `DefaultFailureCode` `60777` nas options e um gancho do kit que cancela o token depois do `Execute`. Ler a chave e o `info_cancel` do log.
- **Bordas `E21`, `E22` e `E23`**, com o resultado da tabela de bordas.
- Ampliar o `UncertainOutcomeTests` existente para conferir o código da causa, que hoje não confere.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/CompensationTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/UncertainOutcomeTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/EndToEndTestKit.cs — modificar, com o gancho de cancelamento

## Critério de aceite

Os testes novos falham: a exceção depois do `Execute` não chama o `Cancel`, e a causa do cancelamento sai como `Business` `60999`. O cenário 68 pode já passar; o Status registra.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 67, 68 e 69; bordas `E21`, `E22` e `E23`
- [x] Os testes que já existiam seguem verdes; os novos falham pelo motivo previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
