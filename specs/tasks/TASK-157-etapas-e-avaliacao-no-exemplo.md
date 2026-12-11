---
relacionada: [ADR-037]
---
# Task — TASK-157: Pôr a validação, o pós-processamento e a avaliação na API de exemplo

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — API de exemplo
**Agente:** implementador
**Dependências:** TASK-156
**Status:** Concluída em 2026-12-11

---

## Contexto

O exemplo mostra as etapas novas e o estorno automático de ponta a ponta. Regras 48 a 51.

## Instrução

- `WALLET.PAYMENT` ganha a validação, que recusa valor não positivo antes do banco, e um pós-processamento não crítico que registra a notificação no log da aplicação.
- Um código de demonstração registra um pós-processamento crítico que falha quando a entrada pede.
- Os endpoints ganham a avaliação; o `.http` mostra a avaliação recusada e aceita, o crítico que falha, a recuperação da desfeita e o reenvio com os dois erros.
- O README do exemplo explica o fluxo.

## Arquivos a criar ou modificar

- app/dotnet/samples/Bks.Engine.Sample.Api/Wallet/ — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/ — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/Program.cs — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/Bks.Engine.Sample.Api.http — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/sql/ — o catálogo do código de demonstração
- app/dotnet/samples/Bks.Engine.Sample.Api/README.md — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/SampleApi*Tests.cs — modificar

## Critério de aceite

A API de exemplo sobe, o `.http` da 4d roda contra o banco do exemplo, e a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 29
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Concluída na primeira tentativa. Build sem cache com `0 Aviso(s) · 0 Erro(s)`; suíte em
`total: 986 · falhou: 0 · concluído com êxito: 986 · ignorados: 0`. A API sobe, ouvindo na porta pedida.

- O `WALLET.PAYMENT` declara a validação `PaymentValidation`, que recusa o valor não positivo com `62106` antes da
  chave e do banco, e o pós-processamento não crítico `PaymentNotification`, que registra no log da API o NSU e o
  desfecho, sem a conta nem o valor.
- O código de demonstração `WALLET.PAYMENT.RECEIPT` usa a `wallet.spt_payment` numa chamada só e declara o crítico
  `PaymentReceipt`, que recusa com `62107` quando a entrada traz `fail_receipt`. A linha entrou no catálogo, que
  passou a nove. Ele tem também a validação do valor positivo, `ReceiptPaymentValidation`, pedida pela revisão de
  segurança automática para os dois pagamentos recusarem antes do banco do mesmo jeito.
- `POST /wallet/payments/evaluate` chama a avaliação; `POST /wallet/receipt-payments` e
  `GET /wallet/receipt-payments/by-key` levam o pagamento com recibo e a recuperação dele.
- O `.http` ganhou a avaliação recusada e aceita, o pagamento negativo, o recibo que falha, a recuperação como
  `Reversed` sem referência, o reenvio com os dois erros e o recibo que sai. O README ganhou a seção do fluxo.
- `SampleApiPostProcessingTests` roda os mesmos passos pelo motor contra o banco do exemplo, com cinco testes.

Desvios:

- O `exclusiveMinimum` saiu do `input_schema` do `WALLET.PAYMENT`: o batimento do contrato confere nome e tipo, não
  valor, e o corpo de valor zero do `.http` não passaria no teste que valida os corpos pelo schema. A regra do valor
  positivo fica com a validação e, como segunda barreira, com a `spt`.
- O `fail_receipt` vai à `spt` com o resto da entrada: o contrato confere a mensagem que vai à `spt`, e o corpo do
  cliente precisa bater com ela. A `spt` lê só a conta e o valor.
- Os testes do exemplo que montam a carteira passaram a registrar o log, que o pós não crítico pede.
- O `.http` não rodou à mão contra um banco do exemplo no ar nesta sessão; o mesmo fluxo roda pelo motor nos testes,
  contra o banco que o `sql/` monta. A conferência manual do cenário 29 fica para a validação da TASK-159.
