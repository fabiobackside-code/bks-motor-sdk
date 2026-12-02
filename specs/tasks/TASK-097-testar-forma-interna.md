---
relacionada: [ADR-039, ADR-053]
---
# Task — TASK-097: Testar a forma interna

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-096
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4. Criado `InternalShapeTests`, que acha
os tipos pelo nome no assembly, para seguir compilando depois da 098; o `MethodLengthTests` passou a medir
toda a árvore de `src/Bks.Engine/`, com a lista nominal `Exempted` vazia e um teste que a mantém vazia. O
`ActionMaskTests` não mudou: os casos chamam o `Compose` com os `bool`, a única assinatura que compila hoje,
e passam à `CatalogEntry` na 098, com as mesmas asserções. Build com `0 Aviso(s) · 0 Erro(s)`; testes com
`total: 589 · falhou: 6 · ignorados: 0`, todos previstos:
- cenário 81: `Compose` e `Translate` com `bool` e sem `CatalogEntry`; a `CatalogEntry` em `Internal.Ports`;
  a guarda de `Internal/Domain/` sem referência a `Internal.Ports` já passa;
- cenário 82: o `CompensateAsync` com dois `Func`;
- cenário 83: `RuledAsync`, `ConfirmedAsync`, `Replied`, `AuthorizedRowAsync`, `WithReportable` e `Reported`;
- cenário 84: duas criações, no `SptReply` e no `BksActionMessage`, e o `JsonSerializerOptions.Web` do batimento;
- cenário 85: já passa, sem método acima de 30 linhas na árvore.

---

## Contexto

Refatorações que a 4b, a 4c e a 4d vão encontrar: a `CatalogEntry` no lugar dos `bool`, a compensação sem função de ordem superior, os nomes de verbo, uma `JsonSerializerOptions` só e o teto de 30 linhas na árvore inteira. Regras 96 a 100 da especificação de feature (FEAT).

## Instrução

- **Cenário 81:** reflexão sobre `ActionMask.Compose` e `SptReply.Translate`, e a inspeção de que `Internal/Domain/` não referencia `Bks.Engine.Internal.Ports`.
- **Cenário 82:** reflexão sobre os parâmetros de `ActionGateway.CompensateAsync`.
- **Cenário 83:** reflexão sobre os nomes dos métodos privados dos três tipos.
- **Cenário 84:** inspeção das criações de `JsonSerializerOptions` em `src/Bks.Engine/`.
- **Cenário 85:** o `MethodLengthTests` passa a medir toda a árvore, com a lista nominal vazia e o caso plantado.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Internal/Domain/ActionMaskTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Architecture/InternalShapeTests.cs — criar
- app/dotnet/tests/Bks.Engine.Tests/Architecture/MethodLengthTests.cs — modificar

## Critério de aceite

Os cenários 81 a 84 falham pelo estado de hoje. O 85 pode já passar, porque o parecer mediu todos os métodos com 30 linhas ou menos; o Status registra.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 81, 82, 83, 84 e 85
- [x] Os testes que já existiam seguem verdes; os novos falham pelo motivo previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
