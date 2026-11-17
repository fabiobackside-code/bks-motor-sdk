# Task — TASK-022: Ajustar o esqueleto ao layout de Internal/

**Feature:** marco `F1` — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Setup
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-005
**Status:** Concluída em 2026-10-28 — `0 Aviso(s)`, `0 Erro(s)`; `total: 12 · falhou: 0`; um `.nupkg`, `Bks.Engine.1.0.0.nupkg`

---

## Contexto

O esqueleto da TASK-003 nasceu com `Internal/Idempotency/Database/` e `Internal/Idempotency/Cache/`, que saíram com a idempotência pelo tipo do executor. A regra 1 da FEAT, ajustada em 2026-10-28, pede uma pergunta por pasta: `Session/`, `Pipeline/`, `Contract/`, `Ports/`, `Domain/` e `Database/PostgreSql/`. A superfície aprovada (regra 19) precisa da lista em `tests/Bks.Engine.Tests/PublicApi/` e do XML de documentação do assembly.

## Instrução

Remover `Internal/Idempotency/` e criar as pastas que faltam em `Internal/`, cada uma com `.gitkeep`. Criar `tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` vazio e copiá-lo para a saída do teste. Ligar `GenerateDocumentationFile` no `Bks.Engine.csproj`.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Internal/Idempotency/` — remover
- `app/dotnet/src/Bks.Engine/Internal/{Session,Contract,Ports,Domain}/.gitkeep` — criar
- `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` — criar, vazio
- `app/dotnet/tests/Bks.Engine.Tests/Bks.Engine.Tests.csproj` — copiar a lista para a saída
- `app/dotnet/src/Bks.Engine/Bks.Engine.csproj` — `GenerateDocumentationFile`

## Critério de aceite

Ter o layout do cenário 28, com `dotnet build` em `0 Aviso(s)` e `0 Erro(s)`, `dotnet pack` gerando um `.nupkg` e os testes existentes verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenários 1, 4 e 28
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
