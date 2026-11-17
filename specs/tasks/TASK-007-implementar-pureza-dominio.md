# Task — TASK-007: Implementar a guarda de pureza de domínio

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-006
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 20 · falhou: 0 · ignorados: 0`

---

## Contexto

Os testes da TASK-006 estão vermelhos. O detector é classe estática `internal` que recebe o que inspecionar e devolve `IReadOnlyList<string>` de violações. Listas de regra vêm do leitor de documentos, nunca de literal no detector, salvo as da regra 11.

## Instrução

Implementar o detector da guarda de pureza de domínio que faz os testes da TASK-006 passarem.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/DomainPurityDetector.cs` — criar

## Critério de aceite

Fazer os testes da TASK-006 passarem, com o teste "nenhuma violação" verde sobre o esqueleto.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenários 8, 9 e 11; E1 e E22
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
