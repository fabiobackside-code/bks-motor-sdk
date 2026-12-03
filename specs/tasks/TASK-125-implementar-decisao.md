---
relacionada: [ADR-019, ADR-023, ADR-029, ADR-039, ADR-042]
---
# Task — TASK-125: Fazer a decisão como tipo interno próprio

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — decisão
**Agente:** implementador
**Dependências:** TASK-124
**Status:** Pendente

---

## Contexto

A decisão lê o log, confere o cabeçalho, aplica a tabela, reidrata e chama o gateway. Regras 11 a 32.

## Instrução

- `IBksSession.ConfirmPendingAsync<TOut>` e `CancelPendingAsync<TOut>` e a implementação na sessão.
- Tipo interno em `Internal/Pipeline/` para a decisão; leitura do log pela `bks.spx_recover_transaction`, atrás de uma porta interna.
- `60701` sem distinguir ausente, outro código e outro tenant; `60700` nomeando o campo, sem valores; tabela de aceitação; reenvio sem `spt`.
- Reidratação: `rehydrate` ou `create` com `ReadInput<TIn>()`; `60704` no nulo; `50002` na exceção e na entrada fora do `TIn`; `50106` na saída fora do `TOut`.
- `Confirm` pelo gateway com o cabeçalho e a chave da execução; `Cancel` com a causa `60705`.
- A falha não compensa; o cancelamento da chamada é relançado; o efeito depois da `spt` não muda o resultado.
- A tabela de saltos do `ARCHITECTURE.md` atualizada junto do teste; lista aprovada com as rotas.
- Vindos da TASK-124:
  - o `60700` nomeia o campo pelo nome da propriedade: `UserId`, `DeviceId`, `Channel`, `IdempotencyKey` e
    `ApproverId`. É o que `DecisionTests` confere;
  - o teste de saltos das decisões usa os dublês do `PipelineTestKit`. A porta nova de leitura do log ganha
    lá um dublê que devolve a transação 1 da nota pendente, com o cabeçalho da convenção;
  - `SimultaneousConfirmAndCancel_RecordOneDecision` e `HundredRaces_EachPendingEndsWithOneDecision`
    devem acusar a corrida: a etapa 1 do `Cancel` na `bks.spx_log_transaction` só exige
    `reversed_at IS NULL`, e não `status = 'P'`. A correção é desta TASK, no SQL do log.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/IBksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Session/BksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/PendingDecision.cs — criar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionErrors.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Ports/ — porta de leitura do log, criar
- app/dotnet/src/Bks.Engine/Internal/Database/PostgreSql/ — adapter da leitura, criar

## Critério de aceite

Os cenários 8 a 19 e 22 passam; a suíte inteira fica verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 8 a 19, 22
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
