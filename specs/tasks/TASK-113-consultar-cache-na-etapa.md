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
**Status:** Concluída em 2026-12-03, tentativa 1 do LOOP-4. O `IdempotencyCacheProbe`, em
`Internal/Pipeline/`, monta a consulta, trata exceção e falha do cache como falha, relança o cancelamento da
chamada e marca no span o `bks.idempotency.cache.outcome` e o evento `bks.error`, com o código do erro ou o
tipo da exceção, sem mensagem. A etapa da chave consulta o cache antes do banco, e a entrada vira reenvio
pelo `KeyReplay`. A sessão resolve o cache do próprio escopo, só quando ele está registrado. Build com
`0 Aviso(s) · 0 Erro(s)`; testes com `total: 708 · falhou: 0`, em três rodadas seguidas.

O `KeyRaceTests` das cem rodadas falhava de vez em quando com `40010`: sem sincronia, a segunda chamada
pode ler a chave já em andamento, que a regra 9 responde com `40010` desde a TASK-111. O teste passou a
conferir uma execução só por chave. O teste sincronizado segue estrito em `40008`. FEAT e TEST, cenário 6,
anotados.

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 12 a 17, 20, 21
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
