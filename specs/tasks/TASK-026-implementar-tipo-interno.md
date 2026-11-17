# Task — TASK-026: Implementar a guarda de tipo interno no lugar

**Feature:** marco `F1` — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-025
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 102 · falhou: 0 · ignorados: 0`

---

## Contexto

Os testes da TASK-025 estão vermelhos. O detector recebe os tipos e o prefixo de namespace do assembly e devolve `IReadOnlyList<string>` de violações, nomeando tipo e namespace.

## Instrução

Implementar o detector da guarda de tipo interno no lugar que faz os testes da TASK-025 passarem.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/InternalPlacementDetector.cs` — criar

## Critério de aceite

Fazer os testes da TASK-025 passarem, com o teste "nenhuma violação" verde sobre o esqueleto.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenários 8 e 26; E26 e E27
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
