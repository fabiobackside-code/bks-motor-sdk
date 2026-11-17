# Task — TASK-024: Implementar a guarda de superfície aprovada

**Feature:** marco `F1` — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-023
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 96 · falhou: 0 · ignorados: 0`. A linha da lista é o ID de documentação do C#; o confronto do ID gerado com o do compilador fica para a primeira entrega com tipo público

---

## Contexto

Os testes da TASK-023 estão vermelhos. O detector é classe estática `internal` que recebe os membros, as linhas da lista e o XML, e devolve `IReadOnlyList<string>` de violações. A forma da linha é a que o próprio detector gera: namespace, tipo e assinatura do membro.

## Instrução

Implementar o detector da guarda de superfície aprovada que faz os testes da TASK-023 passarem.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/ApprovedSurfaceDetector.cs` — criar

## Critério de aceite

Fazer os testes da TASK-023 passarem, com o teste "nenhuma violação" verde sobre o esqueleto e a lista vazia.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenários 8 e 25; E24 e E25
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
