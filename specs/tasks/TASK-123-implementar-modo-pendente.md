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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 1 a 7
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
