---
relacionada: [ADR-009, ADR-059]
---
# Task — TASK-090: Criar o `BksErrorCodes` e levar os códigos às fábricas

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — `BksErrorCodes`
**Agente:** implementador
**Dependências:** TASK-089
**Status:** Concluída em 2026-12-01, na primeira tentativa do LOOP-4. Criado `BksErrorCodes`, com as 35
constantes; as fábricas usam as constantes. Os literais do leitor do catálogo viraram as fábricas
`PostgreSqlErrors.CatalogEntryNotFound` e `SptNameOutOfFormat`. Em `ActionMask` e `InMemorySecretProvider`,
o literal deu lugar à constante, no mesmo ponto: a máscara não tem fábrica própria e a mensagem do segredo
leva o nome. As constantes locais do `ActionGateway` saíram. `PostgreSqlConnection.Of` substitui os três
casts. Build com `0 Aviso(s) · 0 Erro(s)`; testes com `total: 545 · falhou: 0 · ignorados: 0`.

---

## Contexto

Regras 90 a 92 da especificação de feature (FEAT). As constantes são contrato no 1.0.0: nome e valor saem da tabela da regra 90, sem variação.

## Instrução

- Criar `Sessions/Results/BksErrorCodes.cs`, com as 35 constantes e documentação XML de uma linha em cada.
- Trocar todo literal de código das fábricas pela constante. Levar a fábricas os literais de `PostgreSqlCatalogReader` (`50101`, `50102`), de `ActionMask` (`40006`), de `InMemorySecretProvider` (`52001`) e as constantes locais de `ActionGateway` (`50104`, `50107`).
- O padrão de `BksEngineOptions.DefaultFailureCode` passa a `BksErrorCodes.TransactionNotCompleted`.
- Criar `PostgreSqlConnection.Of(IDatabaseConnection)` com guarda de tipo, que lança `InvalidOperationException`, e usá-lo em `PostgreSqlCatalogReader`, `PostgreSqlIdempotencyStore` e `PostgreSqlSptRunner`.
- Levar `BksErrorCodes` e cada constante à lista aprovada de `PublicApi/` e ao `VOCABULARIO.md`, como `entregue`.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Sessions/Results/BksErrorCodes.cs — criar
- app/dotnet/src/Bks.Engine/Internal/Pipeline/TransactionErrors.cs, Internal/Session/SessionErrors.cs, Internal/Contract/ContractErrors.cs, Internal/Database/PostgreSql/PostgreSqlErrors.cs — modificar
- app/dotnet/src/Bks.Engine/Internal/Database/PostgreSql/ (o conector, o leitor do catálogo, a chave e o runner) — modificar
- app/dotnet/src/Bks.Engine/Internal/Domain/ActionMask.cs, Internal/Pipeline/ActionGateway.cs, Internal/Session/InMemorySecretProvider.cs, Hosting/BksEngineOptions.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt e docs/canonical/VOCABULARIO.md — modificar

## Critério de aceite

Os cenários 74, 76 e 77 passam; o 75 passa, salvo o `50203`, que ninguém produz ainda. A suíte segue verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 74, 75 (sem o `50203`), 76 e 77
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
