# Task — TASK-041: Abrir o escopo da sessão pelo contêiner

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [TXC]
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-040
**Decisão:** ADR-048
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 189 · falhou: 0`; um `.nupkg`. Prova por mutação: `using Microsoft.Extensions.DependencyInjection` plantado em `Internal/Ports/` faz `DomainPurityTests.NoViolation_InRealCode` falhar; restaurado, verde

---

## Contexto

O ADR-048 ajusta o ADR-031: `Internal/Session/` passa a referenciar `Microsoft.Extensions.DependencyInjection`, como o `NqSessionFactory`, e a porta interna de escopo sai.

## Instrução

Acrescentar ao `PACOTES.md` o papel de abertura da sessão, `Internal/Session/**`, com `Microsoft.Extensions.DependencyInjection`; trocar `ISessionScopeFactory` por `IServiceScopeFactory` na fábrica e na sessão; remover a porta interna e o adaptador aninhado de `Hosting/`.

## Arquivos a criar ou modificar

- `docs/canonical/PACOTES.md` — modificar
- `app/dotnet/src/Bks.Engine/Internal/Session/` — modificar
- `app/dotnet/src/Bks.Engine/Internal/Ports/ISessionScope.cs` — remover
- `app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.ContainerScope.cs` — remover
- `app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Documents/NormativeDocumentReaderTests.cs` — modificar: o documento real tem quatro papéis

## Critério de aceite

A suíte inteira verde, com a guarda de pureza aceitando as abstrações de DI só em `Hosting/` e em `Internal/Session/`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes passando: Cenários 16 e 17 e as bordas E11 e E12, sem regressão
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
