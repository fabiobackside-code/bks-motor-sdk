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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 24
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
