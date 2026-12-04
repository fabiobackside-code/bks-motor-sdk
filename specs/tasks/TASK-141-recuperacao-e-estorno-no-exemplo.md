---
relacionada: [ADR-037, ADR-049]
---
# Task — TASK-141: Pôr a recuperação e o estorno na API de exemplo

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — exemplo
**Agente:** implementador
**Dependências:** TASK-140
**Status:** Pendente

---

## Contexto

A carteira já tem o pagamento pendente. Ela ganha o estorno do pagamento e as rotas de recuperação e
encerramento, para teste manual da superfície. Regras 40 e 41 da especificação de feature.

## Instrução

- `WALLET.PAYMENT.REVERSAL`, com `spt` própria que devolve o valor debitado ao saldo, grava log, usa
  idempotência e lê o NSU (número sequencial único) do pagamento do `p_context`. Registrado com `.Reverses("WALLET.PAYMENT")`.
- A linha do catálogo do exemplo, com as três declarações.
- Os endpoints de recuperação pelo NSU e pela chave, de encerramento e de estorno.
- O `.http` mostra a recuperação de uma pendente, o estorno de um pagamento confirmado, o segundo estorno
  recusado com `60603` e a recuperação da original estornada.
- O teste do cenário 24 roda contra o banco do exemplo; o README do exemplo explica o fluxo.

## Arquivos a criar ou modificar

- app/dotnet/samples/Bks.Engine.Sample.Api/sql/140-spt_payment_reversal.sql — criar
- app/dotnet/samples/Bks.Engine.Sample.Api/sql/800-catalog.sql — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/Wallet/ — envelope, executor e entrada do estorno; o módulo
- app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/ — os endpoints
- app/dotnet/samples/Bks.Engine.Sample.Api/Bks.Engine.Sample.Api.http — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/README.md — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/ — o teste do cenário 24

## Critério de aceite

A API de exemplo sobe; o teste do cenário 24 passa; a suíte inteira fica verde.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 24
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
