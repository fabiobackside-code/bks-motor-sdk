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
**Status:** Concluída em 2026-12-07, na primeira tentativa do LOOP-4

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 10 a 13
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

`CloseUnknownAsync` na sessão e no núcleo `RecoveryExecution`, que passou a ter um só invólucro, o
`RunGuardedAsync`, para a recuperação e o encerramento. A ordem é a da regra 19: registro, uso concorrente,
autorização, catálogo, chave em branco, leitura pela chave, cabeçalho, estado e conclusão. A conclusão usa a
`IdempotencyStep.FailAsync` com a causa `60708`, e o resultado é o estado lido de novo. A pureza da recusa
ficou em `RecoveryRules.CloseRefusal`.

Desvios da instrução:

- **`IIdempotencyStore`:** não mudou. A `FailAsync` serve, e o passo do encerramento fica com a action
  `Execute`, a que ficou sem desfecho. Não existe action de encerramento na máscara da trilha.
- **Canal:** não é conferido à parte. A leitura pela chave já usa o canal da sessão, e a chave de outro canal
  não é achada, com `60706`. Uma conferência dentro do cabeçalho seria código sem caminho.
- **Corrida:** a segunda conclusão recebe `22023` da `bks.spx_idempotency`, pela guarda da chave concluída. O
  motor lê o estado de novo e devolve `60707` com ele. A procedure não mudou.
- **`ExecutionPathTests.cs` e `RecoveryTestKit.cs`:** a rota entrou no teste de saltos, até a porta da chave, e
  o kit passou da reflexão à chamada direta. Ambos fora da lista.
- **`README.md`:** ganhou a seção do encerramento, exigida pela guarda de documentação.
- **`RunGuardedAsync`:** o antigo `RecoverAsync` genérico mudou de nome, e a tabela de saltos da recuperação
  ganhou uma linha.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 867 · falhou: 0 · concluído com êxito: 867 · ignorados: 0`

Correção posterior (achado de segurança, TOCTOU): a conclusão pela `FailAsync` não conferia o log sob o lock
da chave, e uma `spt` atrasada que gravasse a linha entre a apuração e a conclusão deixava a chave encerrada
com efeito gravado, e o motor devolvia sucesso. A conclusão passou a ser condicional no SQL: a
`bks.spx_idempotency` ganhou `p_close_unlogged`, que só conclui a chave em 1 sem linha em
`bks.business_log`, sob o `FOR UPDATE`, e senão devolve `p_rows = 0`. O `IIdempotencyStore` ganhou
`CloseUnloggedAsync`, e o `ConcludeAsync` só devolve sucesso se a procedure concluiu e o estado relido é
`Cancelled` com `60708`; fora disso devolve `60707`. Isto supera os desvios `IIdempotencyStore` e
`Corrida` acima.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 896 · falhou: 0 · concluído com êxito: 896 · ignorados: 0`
