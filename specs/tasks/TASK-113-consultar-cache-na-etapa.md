---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-113: Consultar o cache na etapa, com telemetria

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — cache
**Agente:** implementador
**Dependências:** TASK-112
**Status:** Pendente

---

## Contexto

A etapa da chave consulta o cache antes do banco. Regras 16, 21 a 26, 31, 32, 41 da especificação de feature.

## Instrução

- Lookup com tenant, canal, chave e código; entrada vira reenvio pela mesma montagem do banco; `null` vai ao banco.
- Falha ou exceção: não crítico segue pelo banco; crítico recusa com `50301` e o reportável, sem tocar a chave. `OperationCanceledException` é relançada.
- Span: `bks.idempotency.cache.outcome` só com cache registrado; evento de falha com o código do erro ou o tipo da exceção, sem mensagem.
- O cache é resolvido do contêiner da sessão, sem I/O na composição.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Internal/Pipeline/IdempotencyStep.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionErrors.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionTelemetry.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs — modificar, se o cache entrar pelas portas da execução

## Critério de aceite

Os cenários 12 a 17, 20 e 21 passam; a suíte inteira fica verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 12 a 17, 20, 21
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
