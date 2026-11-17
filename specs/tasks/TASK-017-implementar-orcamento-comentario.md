# Task — TASK-017: Implementar a guarda de orçamento de comentário

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-016
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 82 · falhou: 0 · ignorados: 0`

---

## Contexto

Os testes da TASK-016 estão vermelhos. O detector é classe estática `internal` que recebe o que inspecionar e devolve `IReadOnlyList<string>` de violações. Listas de regra vêm do leitor de documentos, nunca de literal no detector, salvo as da regra 11.

## Instrução

Implementar o detector da guarda de orçamento de comentário que faz os testes da TASK-016 passarem.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/CommentBudgetDetector.cs` — criar

## Critério de aceite

Fazer os testes da TASK-016 passarem, com o teste "nenhuma violação" verde sobre o esqueleto.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenários 8 e 19; E1, E4, E5, E6, E7, E8 e E21
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
