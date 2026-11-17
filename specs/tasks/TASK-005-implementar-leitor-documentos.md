# Task — TASK-005: Implementar o leitor de documentos

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-004
**Status:** Concluída

---

## Contexto

Os testes da TASK-004 estão vermelhos. O leitor é a única fonte das listas de regra das guardas; nenhuma lista fica copiada no código de teste.

## Instrução

Implementar o leitor de `PACOTES.md` e `VOCABULARIO.md` que faz os testes da TASK-004 passarem.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Documents/` — criar o leitor e os `record`s de linha

## Critério de aceite

Fazer os testes da TASK-004 passarem.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: E2
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo

## Registro

- 2026-10-12, LOOP-4 em uma tentativa.
- `NormativeDocumentReader` lê as tabelas por título de seção (`##`) e subseção (`###`): primeira linha da tabela é cabeçalho, a de traços é separador; crase é removida da célula.
- `dotnet build Bks.Engine.slnx`: `0 Aviso(s)`, `0 Erro(s)`.
- `dotnet test Bks.Engine.slnx`: `total: 12 · falhou: 0 · concluído com êxito: 12 · ignorados: 0`.
- `ARCHITECTURE.md` §3 registra de onde vêm as listas das guardas e a forma fixa dos documentos.
