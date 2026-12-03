---
relacionada: [ADR-040, ADR-042, ADR-054]
---
# Task — TASK-122: Testar o modo pendente e reescrever o teste da chave aguardando

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — pendente
**Agente:** testador
**Dependências:** TASK-121
**Status:** Pendente

---

## Contexto

A rota `ExecutePendingAsync`, a chave em 4 e o reenvio dela. Regras 1 a 10 e 39.

## Instrução

- Cenários 1 a 7 e a borda `E4`.
- `ReplayTests.AwaitingDecision_Returns40010_AndChangesNothing` passa a provar o reenvio da saída gravada, com o nome novo.
- O repositório de chave de teste ganha a falha programada na gravação do estado 4, para o cenário 6.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/PendingModeTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/ReplayTests.cs — modificar

## Critério de aceite

Os testes novos falham pela ausência da rota; os demais seguem verdes.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 1 a 7; `E4`
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto, e os reescritos pela regra 39
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
