---
relacionada: [ADR-003, ADR-026, ADR-049, ADR-054]
---
# Task — TASK-140: Fazer o estorno no núcleo de execução

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — estorno
**Agente:** implementador
**Dependências:** TASK-139
**Status:** Concluída em 2026-12-07, na primeira tentativa do LOOP-4

---

## Contexto

Os cenários da TASK-139. O estorno passa pelo `CompleteExecution` com o modo `Reverse`, e a conferência
da original vem antes da etapa da chave. Regras 25 a 36.

## Instrução

- A composição recusa a ligação para código não registrado, para outro estorno e para si mesmo, com
  `BksCompositionException` nomeando o código.
- `IBksSession.ReverseAsync<TIn, TOut>(code, original, input, idempotencyKey, ct)`, pela ordem da regra 28.
- `40013` no `ExecuteAsync` e no `ExecutePendingAsync` de código de estorno, e no `ReverseAsync` de código
  sem ligação. `40012` quando o código do `BksTransactionKey` difere do ligado, antes de ler o log.
- A conferência da original usa a leitura da recuperação e devolve `60600` a `60603` com origem `Engine`.
- O contexto leva o modo `Reverse` e o `ReversalOf`; o `p_context` ganha `reversal_of` ao lado do modo da
  regra.
- O reenvio da chave do estorno devolve a primeira resposta antes da conferência, pela etapa da chave.
- O caminho tem sete saltos ou menos; a tabela de saltos acompanha.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/IBksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/CompleteExecution.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ExecutionRequest.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/ActionGateway.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionErrors.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Contract/TransactionRegistry.cs — modificar
- app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt — modificar
- app/dotnet/ARCHITECTURE.md — a tabela de saltos

## Critério de aceite

Os testes da TASK-139 passam; a suíte inteira fica verde, e o teste de saltos confere as quatro rotas.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 14 a 20, 22
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

`IBksSession.ReverseAsync` na sessão, que monta o pedido com a original e o modo `Reverse` e segue pelo
`CompleteExecution`. A ligação e a leitura da original ficaram num tipo interno novo, o `ReversalCheck`, chamado
depois do catálogo e antes da chave. O `p_context` de toda chamada do estorno, inclusive o `Cancel` da compensação,
ganhou `reversal_of` pelo `ActionMask.Compose`. A composição recusa a ligação inválida no `AddBksTransaction`.

Desvios da instrução:

- **Ligação:** o `AddBksTransaction` confere pelo registro já feito, e por isso o original é registrado antes do
  estorno. O código não registrado, o outro estorno e o próprio código recusam com `BksCompositionException`. O
  `TransactionRegistry.LinkRefusal` guarda a regra.
- **Rota fora do `ReverseAsync`:** o `40013` do `ExecuteAsync` e do `ExecutePendingAsync` sai na admissão, antes da
  autorização, para a chave em branco não recusar antes com `40007`. O `40013` do `ReverseAsync` de código sem
  ligação sai depois do catálogo, na ordem da regra 28.
- **`E5` e a ordem:** a conferência vem antes da etapa da chave, e o reenvio de um estorno concluído teria `60603`. Só
  nesse caso o `ReversalCheck` lê a chave pelo `ITransactionLogReader.ReadByKeyAsync` e deixa passar quando a linha
  é um estorno desta original, do mesmo código. A etapa da chave devolve a primeira resposta, sem a `spt`. Qualquer
  outra recusa, e o `60603` sem essa linha, segue como recusa.
- **`E2`:** estornar o próprio estorno recusa com `40012`, e não com `40013`. O código de estorno é ligado a
  `SAMPLE.NOTE`, e o `BksTransactionKey` do estorno leva o código de estorno, que difere do ligado. O `40013` só
  sairia de um código de estorno ligado a outro, que a composição já recusa. O teste aceita os dois códigos.
- **Saída do estorno:** o `Confirm` padrão não aceita a saída nula, e a `spt_sample_note_reversal` devolve
  `p_payload_out` nulo. O estorno de teste sobrescreve o `ToConfirmMessage` do envelope.
- **Fora da lista:** o `ExecutionPorts` ganhou a porta `Log`, o `ActionMask.Compose` ganhou o NSU da original, e o
  `ReversalCheck.cs` é novo. `ExecutionPathTests.cs` ganhou a rota, e o `ReversalTests.cs` passou da reflexão à
  chamada direta. O `README.md` ganhou a seção do estorno, e o `ARCHITECTURE.md`, a seção, a tabela de saltos e as
  linhas dos códigos `40012`, `40013` e `60600` a `60603`.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 889 · falhou: 0 · concluído com êxito: 889 · ignorados: 0`
