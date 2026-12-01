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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 67, 68 e 69; bordas `E21`, `E22` e `E23`
- [ ] Os testes que já existiam seguem verdes; os novos falham pelo motivo previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
