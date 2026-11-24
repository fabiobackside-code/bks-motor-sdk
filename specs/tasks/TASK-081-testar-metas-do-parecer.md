---
relacionada: [ADR-039, ADR-041, ADR-053]
---
# Task — TASK-081: Testar as metas do parecer NQuantic

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-080
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4. Escritos `ExecutionPathTests.cs`,
`MethodLengthTests.cs` e `Samples/MethodLengthSamples.cs`. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 454 · falhou: 3 · ignorados: 0`. Os testes que já existiam seguem verdes. O que cada vermelho
aponta para a TASK-082:
- cenário 48: há 14 métodos do motor entre `BksSession.ExecuteAsync` e o runner, para um teto de 6:
  `CompleteExecution.ExecuteAsync`, `GuardedAsync`, `EnterAsync`, `PipelineStep.RunAsync`, de novo
  `EnterAsync`, `RunExecutorAsync`, `TransactionRegistration.RunAsync`, `BksTransactionalExecutor.RunAsync`,
  `ConductAsync`, `ActionGateway.RunAsync`, de novo `ConductAsync`, `BksTransactionalExecutor.ExecuteAsync`,
  `ActionGateway.Bind` e `CallAsync`;
- cenário 48: o `ARCHITECTURE.md` não tem a seção `### O caminho salto a salto`;
- cenário 49: o `PostgreSqlSptRunner.CommandOf` tem 36 linhas.

Já passa a conferência de que o `RunAsync` do runner PostgreSQL chama o driver, `ExecuteReaderAsync`, nele
mesmo. A pilha é lida com os métodos de máquina de estado e os lambdas resolvidos para o método de
origem, e os repetidos em sequência contam uma vez. A tabela da seção do ARCHITECTURE é lida pelas linhas
`| n | `Tipo.Método` | …`, da entrada `BksSession.ExecuteAsync` ao `PostgreSqlSptRunner.RunAsync`.

---

## Contexto

O parecer NQuantic de 08/11 deixou duas metas que viram teste de arquitetura: no máximo sete saltos de
`IBksSession.ExecuteAsync` ao driver, e no máximo 30 linhas por método no runner e no batimento, sem
exceção. São as regras 70 e 71 da FEAT (especificação de feature). O teto de linhas é teste desta FEAT,
não guarda nova do inventário.

## Instrução

- **Cenário 48:** com as portas internas dubladas, completando de forma síncrona, o runner dublê captura a
  pilha. Contar os métodos do `Bks.Engine` entre `ExecuteAsync` e o runner, resolvendo os métodos de
  máquina de estado assíncrona para o método de origem: no máximo seis. Conferir, pelo código-fonte, que o
  método do runner PostgreSQL que faz o `CALL` chama o driver nele mesmo. Conferir que a sequência é a da
  seção do caminho salto a salto do `ARCHITECTURE.md`.
- **Cenário 49:** medir as linhas de cada método do runner e do batimento pelo código-fonte; nenhum acima
  de 30. Um método plantado com 31 linhas, num exemplo dentro do teste, é recusado e nomeado.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/ExecutionPathTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Architecture/MethodLengthTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Samples/MethodLengthSamples.cs` — criar

## Critério de aceite

O cenário 48 falha enquanto o `ARCHITECTURE.md` não tiver a seção do caminho salto a salto. O cenário 49
recusa o plantado; se algum método real passar de 30 linhas, o teste o nomeia, e a TASK-082 corrige.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes escritos como teste: 48 e 49
- [x] Os testes que já existiam seguem verdes
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
