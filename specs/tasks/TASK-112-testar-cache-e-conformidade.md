---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-112: Testar o cache, a telemetria e a conformidade

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Assert — cache
**Agente:** implementador
**Dependências:** TASK-111
**Status:** Concluída em 2026-12-03, tentativa 2 do LOOP-4. Escritos `TestIdempotencyCache`, com os
modos de responder, cair, lançar e esperar o cancelamento; `IdempotencyCacheTests`, com os cenários 12 a 17
e 20 e as bordas `E4` e `E5`; a classe base `IdempotencyCacheConformance` e a classe que a roda contra um
cache em memória, verde. O kit ganhou o gancho `configure` no `Engine`. Build com `0 Aviso(s) · 0 Erro(s)`;
testes com `total: 704 · falhou: 11 · concluído com êxito: 693 · ignorados: 0`, em duas rodadas seguidas.
Os 11 são os previstos, de `IdempotencyCacheTests`: a etapa ainda não consulta o cache.

As quatro falhas do `ErrorMappingTests` na suíte inteira eram `SQLSTATE 53300`, `too_many_connections`.
Cada teste cria uma base, e o motor abre nela um pool próprio, cuja conexão ociosa durava 300 s, o padrão
do Npgsql. Os testes novos levaram a soma acima do `max_connections` de 100 do contêiner. O
`AdapterTestKit.EngineConnectionString` passou a fechar a ociosa em 5 s, com poda a cada 1 s. O motor não
mudou.

Ponto para o autor: o construtor de `BksIdempotencyLookup` não é público, e quem copia a suíte de
conformidade não consegue montar a consulta. A suíte usa reflexão no construtor interno. A alternativa é
tornar o construtor público, o que muda a superfície aprovada.

---

## Contexto

O cache entra na frente do banco, e a falha dele segue pelo banco ou recusa, conforme o registro. Regras 16, 21 a 26, 31, 32, 41 da especificação de feature.

## Instrução

- O cache de teste com os quatro modos e a contagem de consultas, no kit da suíte.
- **Cenários 12 a 17 e 20**, com os atributos do span e o evento de falha sem a mensagem marcada.
- **Cenário 21:** a classe base `IdempotencyCacheConformance` em `tests/Bks.Engine.Tests/Contracts/`, com os casos da regra 25 e a classe que roda contra o cache em memória de teste. Ela passa já nesta tarefa, porque não depende do motor.
- Bordas `E4` e `E5`.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/IdempotencyCacheTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/TestIdempotencyCache.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Contracts/IdempotencyCacheConformance.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Contracts/InMemoryIdempotencyCacheConformanceTests.cs — criar

## Critério de aceite

Os cenários 12 a 17 e 20 falham, porque a etapa não consulta o cache; o 21 passa.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 12 a 17, 20, 21; bordas `E4` e `E5`
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
