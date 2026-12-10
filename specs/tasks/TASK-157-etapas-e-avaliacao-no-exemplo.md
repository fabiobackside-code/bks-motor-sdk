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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 29
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
