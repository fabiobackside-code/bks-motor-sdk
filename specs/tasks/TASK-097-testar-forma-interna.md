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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 81, 82, 83, 84 e 85
- [ ] Os testes que já existiam seguem verdes; os novos falham pelo motivo previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
