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
**Status:** Em andamento em 2026-12-02, tentativa 1 do LOOP-4. Escritos `TestIdempotencyCache`, com
os modos de responder, cair, lançar e esperar o cancelamento; `IdempotencyCacheTests`, com os cenários 12 a
17 e 20 e as bordas `E4` e `E5`; a classe base `IdempotencyCacheConformance` e a classe que a roda contra
um cache em memória, verde. O kit ganhou o gancho `configure` no `Engine`. Build com
`0 Aviso(s) · 0 Erro(s)`; testes com `total: 704 · falhou: 15 · concluído com êxito: 689 · ignorados: 0`:
- 11 previstos, de `IdempotencyCacheTests`: a etapa ainda não consulta o cache;
- 4 **não previstos**, de `ErrorMappingTests`: passam sozinhos (`total: 7 · falhou: 0`) e falham na suíte
  inteira, com `50105` no lugar de `50103` e de `Business`. Não é o teste do cancelamento: sem ele, três
  seguem falhando. A causa não foi achada; é o primeiro passo da próxima sessão, antes da TASK-113.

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 12 a 17, 20, 21; bordas `E4` e `E5`
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
