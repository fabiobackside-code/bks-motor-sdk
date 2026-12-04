---
relacionada: [ADR-019, ADR-049, ADR-053]
---
# Task — TASK-138: Fazer o encerramento

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — encerramento
**Agente:** implementador
**Dependências:** TASK-137
**Status:** Pendente

---

## Contexto

Os cenários da TASK-137. O encerramento mora no mesmo tipo interno da recuperação. Regras 18 a 24 e 36.

## Instrução

- `IBksSession.CloseUnknownAsync(code, idempotencyKey, ct)`, pela ordem da regra 19.
- O cabeçalho compara usuário, dispositivo e canal da sessão com os da chave, nessa ordem, com `60700`
  nomeando o campo e sem os valores.
- Só `ExecutionUnknown` passa; o resto recusa com `60707`, nomeando o estado.
- A conclusão usa a `bks.spx_idempotency` com o estado de erro e a causa `60708`, sob o lock da própria
  procedure; ela grava o passo na trilha. A chamada que perde a corrida recebe `60707` com `Cancelled`.
- O resultado é o `BksTransactionState` relido depois da conclusão.
- O caminho tem sete saltos ou menos; a tabela de saltos acompanha.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/IBksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/RecoveryExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionErrors.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Ports/IIdempotencyStore.cs — modificar, se a conclusão pedir
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt — modificar
- app/dotnet/ARCHITECTURE.md — a tabela de saltos

## Critério de aceite

Os testes da TASK-137 passam; a suíte inteira fica verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 10 a 13
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
