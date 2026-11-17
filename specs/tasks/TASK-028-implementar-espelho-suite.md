# Task — TASK-028: Implementar a guarda de espelho da suíte

**Feature:** marco `F1` — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-027
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 108 · falhou: 0 · ignorados: 0`

---

## Contexto

Os testes da TASK-027 estão vermelhos. O detector recebe as pastas relativas das duas árvores e devolve `IReadOnlyList<string>` de violações, nomeando a pasta sem par.

## Instrução

Implementar o detector da guarda de espelho da suíte que faz os testes da TASK-027 passarem.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/SuiteMirrorDetector.cs` — criar

## Critério de aceite

Fazer os testes da TASK-027 passarem, com o teste "nenhuma violação" verde sobre o esqueleto.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenários 8 e 27; E28 e E29
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
