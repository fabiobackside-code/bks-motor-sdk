---
relacionada: [ADR-037, ADR-042]
---
# Task — TASK-126: Pôr o pagamento pendente na API de exemplo

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — exemplo
**Agente:** implementador
**Dependências:** TASK-125
**Status:** Concluída em 2026-12-03, na segunda tentativa do LOOP-4

---

## Contexto

A carteira ganha o pagamento pendente com `rehydrate`. Regras 10 e 36 a 38.

## Instrução

- Esquema da carteira com a reserva; `spt` do pagamento: `Execute` reserva, `Confirm` debita, `Cancel` libera; linha no catálogo com log e idempotência.
- Registro com `.Envelope(create, rehydrate)`.
- Endpoints da execução pendente e das duas decisões; o endpoint pendente não aquece o cache.
- `.http` com o fluxo do cenário 24; README do exemplo.
- Teste de integração do cenário 24 contra o banco do exemplo.

## Arquivos a criar ou modificar

- app/dotnet/samples/Bks.Engine.Sample.Api/sql/ — modificar e criar
- app/dotnet/samples/Bks.Engine.Sample.Api/Transactions/ — modificar e criar
- app/dotnet/samples/Bks.Engine.Sample.Api/Program.cs — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/README.md — modificar
- o `.http` do exemplo — modificar
- app/dotnet/tests/Bks.Engine.Tests/Sql/ — teste do exemplo, criar

## Critério de aceite

O cenário 24 passa; a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 24
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

A carteira ganhou o `WALLET.PAYMENT`. A conta tem a coluna `reserved`, e a tabela `wallet.payment` guarda cada
pagamento. A `spt` `wallet.spt_payment` reserva no `Execute`, debita no `Confirm` e libera no `Cancel`; recusa o
valor não positivo com `62103` e a conta sem saldo livre com `62104`. A linha do catálogo grava log e usa
idempotência.

O registro usa `Envelope(create, rehydrate)`: o envelope leva a `PaymentOrder`, a mensagem que o log grava, e o
`PaymentEnvelope.Rehydrate` a lê na decisão. As rotas novas são `POST /wallet/payments`, pendente e sem aquecer o
cache, e `POST /wallet/payments/{id}/confirm` e `/cancel`, pelos métodos `MapPendingTransaction` e `MapDecision`.

O `SamplePaymentTests` cobre o cenário 24 e o caso b contra o banco do exemplo. O `.http` e o README do exemplo
mostram o mesmo fluxo. Dois testes existentes do exemplo ganharam a linha e a rota novas.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 786 · falhou: 0 · ignorados: 0`
