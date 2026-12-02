---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-110: Testar o reenvio pelo banco e reescrever os dois testes do 40008

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Assert — reenvio
**Agente:** implementador
**Dependências:** TASK-109
**Status:** Pendente

---

## Contexto

O reenvio de chave concluída devolve a primeira resposta; a chave em andamento ou aguardando decisão recebe `40010`; a chave de outro código, `40008`. Regras 5 a 15, 37, 39 da especificação de feature.

## Instrução

- **Cenários 1 a 5, 7, 8 e 10**, integração, com o retrato da chave antes e depois do reenvio.
- **Cenário 6:** `KeyRaceTests` sem mudança.
- Reescrever `HappyPathTests.KeyAlreadyRegistered_Returns40008_AndLeavesEverythingAsItWas` para o reenvio do sucesso e `UncertainOutcomeTests.ResendAfterTheConfirmTimeout_Returns40008_AndTheKeyStaysAt1` para o `40010`, com nomes que digam o comportamento novo.
- O kit ganha a linha de catálogo `SAMPLE.NOTE.OTHER` e a gravação à mão de chave em 2, 3 e 4.
- Bordas `E1`, `E2`, `E3` e `E6`.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/ReplayTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/HappyPathTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/UncertainOutcomeTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/EndToEndTestKit.cs — modificar

## Critério de aceite

Os testes novos e os dois reescritos falham: o motor ainda recusa todo reenvio com `40008`. O cenário 6 e a borda `E3` podem já passar; o Status registra.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 1 a 8, 10; bordas `E1` a `E3` e `E6`
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
