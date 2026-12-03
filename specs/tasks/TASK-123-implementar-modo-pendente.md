---
relacionada: [ADR-040, ADR-042, ADR-054]
---
# Task — TASK-123: Fazer o modo pendente no núcleo de execução

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — pendente
**Agente:** implementador
**Dependências:** TASK-122
**Status:** Concluída em 2026-12-03

---

## Contexto

O `ExecutePendingAsync` passa pelo mesmo núcleo do `ExecuteAsync`, com o modo no contexto. Regras 1 a 10 e 32.

## Instrução

- `IBksSession.ExecutePendingAsync<TIn, TOut>` e a implementação na sessão.
- O núcleo recebe o modo; o executor para depois do `Execute` no `Pending`; a falha depois do `Execute` compensa como hoje.
- `40011` no código sem `writes_log`, antes da etapa da chave.
- Depois do `Execute`, com idempotência, a chave vai a 4 com o `TransactionId` e a saída; a falha vira evento no span sem mensagem, e o resultado é mantido.
- A etapa da chave devolve o reenvio da chave em 4.
- Lista aprovada em `PublicApi/` com a rota.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/IBksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/IdempotencyStep.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Ports/IIdempotencyStore.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Transactions/BksTransactionalExecutor.cs — modificar

## Critério de aceite

Os cenários 1 a 7 passam; a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 1 a 7
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na segunda tentativa do LOOP-4. A primeira caiu em três guardas de arquitetura, com o registro
em `sessions/2026-12-03-loop.md`.

- **Sessão:** a rota `IBksSession.ExecutePendingAsync` passa o modo no `ExecutionRequest`.
- **Núcleo:** recusa com `40011` o código sem `writes_log`, antes da exigência da chave. A máscara de
  autorização é a do modo completo, porque a regra 40 manda nada mudar na autorização.
- **Gateway:** guarda a saída da `spt` do `Execute`, e o executor para depois do `Execute` no modo
  pendente.
- **Chave:** vai a 4 pela porta nova `IIdempotencyStore.AwaitDecisionAsync`, num span
  `bks.idempotency.check` próprio. A falha vira evento `bks.error`, sem a mensagem, e o resultado se
  mantém. A etapa `[20]` devolve o reenvio da chave em 4.
- **Testes:** os dublês da porta ganharam o método novo, e `PendingModeTests` chama a rota direto, sem
  reflexão.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 741 · falhou: 0 · ignorados: 0`
