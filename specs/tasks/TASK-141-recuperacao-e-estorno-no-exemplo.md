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
**Status:** Concluída em 2026-12-07, na primeira tentativa do LOOP-4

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 24
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

O estorno do pagamento entrou na carteira: o `WALLET.PAYMENT.REVERSAL`, registrado depois do `WALLET.PAYMENT` com
`.Reverses`, a `spt` `wallet.spt_payment_reversal` e a linha do catálogo. A `spt` lê o NSU da original em
`p_context ->> 'reversal_of'`, marca a original pela `bks.spx_reverse_transaction`, devolve o valor ao saldo e
devolve o valor devolvido em `p_payload_out`; o `Cancel` desfaz a marca e o crédito. Os endpoints de
recuperação pelo NSU e pela chave, de encerramento e de estorno seguem o padrão do `TransactionEndpoints`. O
teste do cenário 24, o `.http` e o README cobrem o mesmo fluxo.

Desvios da instrução:

- **Recusa `62105`:** nova, na faixa da carteira, para a original que não é um pagamento debitado.
- **`60708` nas `spt` existentes:** a `130-spt_payment.sql`, a `210-spt_student_create.sql` e a
  `310-spt_doctor_create.sql` ganharam a recusa da etapa 1 do `Execute` do template, e o `COMMENT` de cada uma a cita.
  As quatro consultas não gravam log e ficaram como estavam.
- **Saída da recuperação:** a rota devolve uma visão enxuta, a `TransactionStateView`, sem o cabeçalho nem o que o
  log gravou, em vez do `BksTransactionState` inteiro.
- **Entrada do estorno:** o `PaymentReversalInput` não tem campo, e o corpo é `{}`; a original vem da rota.
- **Fora da lista:** o `SampleApiSqlTests` passou de sete a oito linhas do catálogo, e o `SampleApiShapeTests` ganhou a
  rota do estorno no mapa do `.http`.
- **Conferência da API:** `dotnet run --no-build` sobe e escuta em `http://localhost:5080`; a composição confere a
  ligação do estorno ao subir. O fluxo contra o banco roda no teste do cenário 24.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 897 · falhou: 0 · concluído com êxito: 897 · ignorados: 0`
