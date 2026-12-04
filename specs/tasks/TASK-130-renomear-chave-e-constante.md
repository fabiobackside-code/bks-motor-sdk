---
relacionada: [ADR-061]
---
# Task — TASK-130: Renomear `BksPendingKey` e `PendingModeRequiresLog`

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — renome
**Agente:** implementador
**Dependências:** nenhuma
**Status:** Concluída em 2026-12-04, na primeira tentativa do LOOP-4. O tipo e o arquivo viraram
`BksTransactionKey`, e a constante virou `OperationRequiresLog`, nos 18 arquivos de `app/` e no
`VOCABULARIO.md`; os resumos de contrato dos dois passaram a descrever o uso amplo. Build sem cache com
`0 Aviso(s) · 0 Erro(s)`; testes com `total: 786 · falhou: 0`.

---

## Contexto

Os dois nomes da 4c-1 passam a servir também à recuperação e ao estorno. A troca vem sozinha, antes de
qualquer comportamento, com a suíte verde do começo ao fim. Regra 45 da especificação de feature.

## Instrução

- `BksPendingKey` vira `BksTransactionKey`: o tipo, o arquivo, os parâmetros das decisões, os testes, o
  exemplo e as mensagens que citam o nome. Nada mais muda no tipo.
- `BksErrorCodes.PendingModeRequiresLog` vira `OperationRequiresLog`, e o número segue `40011`.
- A lista aprovada em `PublicApi/` troca as linhas dos dois nomes.
- O `VOCABULARIO.md`, o `README.md` e o `ARCHITECTURE.md` do motor e o README do exemplo trocam o nome.
- Os documentos fechados da 4c-1 (especificação de feature, especificação de teste, TASKs e índice) ficam como estão: registram o nome da época.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/BksPendingKey.cs — renomear para BksTransactionKey.cs
- app/dotnet/src/Bks.Engine/Sessions/IBksSession.cs — modificar
- app/dotnet/src/Bks.Engine/Sessions/Results/BksErrorCodes.cs — modificar
- app/dotnet/src/Bks.Engine/ — os usos internos dos dois nomes
- app/dotnet/tests/Bks.Engine.Tests/ — os usos nos testes e a lista aprovada
- app/dotnet/samples/Bks.Engine.Sample.Api/ — os usos no exemplo
- docs/canonical/VOCABULARIO.md, app/dotnet/README.md, app/dotnet/ARCHITECTURE.md — modificar

## Critério de aceite

Nenhuma ocorrência de `BksPendingKey` ou `PendingModeRequiresLog` em `app/` nem no `VOCABULARIO.md`; a
suíte inteira segue verde, com 786 testes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 23, na parte dos nomes
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
