---
relacionada: [ADR-061]
---
# Task — TASK-129: Renomear o NSU para `TransactionSeqLogId` e levá-lo ao contexto

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — superfície
**Agente:** implementador
**Dependências:** TASK-123
**Status:** Concluída em 2026-12-03

---

## Contexto

O ADR-061 renomeia o NSU do log na superfície pública e põe o número no contexto. Regra 20 da FEAT.
Entra antes da TASK-124, cujos testes conferem o NSU na semente.

## Instrução

- `TransactionId` vira `TransactionSeqLogId` no C# do motor, dos testes e da API de exemplo: `BksResult`,
  `BksPendingKey`, `BksIdempotencyEntry` e os tipos internos. O SQL e o JSON da `spt` não mudam.
- `BksTransactionContext` ganha `long? TransactionSeqLogId`, com `init`; a execução não o preenche.
- A lista aprovada em `PublicApi/`, o `VOCABULARIO.md`, o `README.md` e o `ARCHITECTURE.md` com o nome novo.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/**/*.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/**/*.cs — modificar
- app/dotnet/samples/Bks.Engine.Sample.Api/**/*.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt — modificar
- app/dotnet/README.md, app/dotnet/ARCHITECTURE.md, docs/canonical/VOCABULARIO.md — modificar

## Critério de aceite

Nenhum `TransactionId` como identificador no C#; o contexto tem o campo novo; a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

`TransactionId` virou `TransactionSeqLogId` em 41 arquivos de C#, no motor, nos testes e na API de
exemplo, e na lista aprovada. `BksTransactionContext` ganhou `long? TransactionSeqLogId`, só com `init`.

Dois ajustes no caminho:

- **Guarda do contexto:** `TransactionContextTests.Context_HasNoMemberForTheSptReturn` proibia
  `TransactionId` no contexto, pelo item 7 do ADR-053. O ADR-061 passou a completar o ADR-053: o campo vem
  de quem decide, nunca do retorno da `spt`, e por isso saiu da lista de fragmentos proibidos. A
  imutabilidade continua garantida pelo `Context_HasNoSetterOtherThanInit`.
- **`VOCABULARIO.md`:** a tabela só aceita tipos, e o `VocabularyTests` recusou o campo. A definição do
  NSU ficou no `ARCHITECTURE.md`, na seção do contexto, e no `README.md`.

- build: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 741 · falhou: 0 · ignorados: 0`
