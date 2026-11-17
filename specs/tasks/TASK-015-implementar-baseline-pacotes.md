# Task — TASK-015: Implementar a guarda de baseline de pacotes

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-014
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 60 · falhou: 0 · ignorados: 0`

---

## Contexto

Os testes da TASK-014 estão vermelhos. O detector é classe estática `internal` que recebe o que inspecionar e devolve `IReadOnlyList<string>` de violações. Listas de regra vêm do leitor de documentos, nunca de literal no detector, salvo as da regra 11.

## Instrução

Implementar o detector da guarda de baseline de pacotes que faz os testes da TASK-014 passarem.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/PackageBaselineDetector.cs` — criar

## Critério de aceite

Fazer os testes da TASK-014 passarem, com o teste "nenhuma violação" verde sobre o esqueleto.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenários 8, 17 e 18; E1, E17 e E18
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
