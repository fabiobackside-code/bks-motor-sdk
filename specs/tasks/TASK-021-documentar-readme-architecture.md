# Task — TASK-021: Documentar README e ARCHITECTURE

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-020
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — os dois arquivos consolidados; README sem código de spec; `writing_guard`: `0 achado(s)`; `0 Aviso(s)`, `total: 112 · falhou: 0`

---

## Contexto

A FEAT exige `app/dotnet/README.md` e `app/dotnet/ARCHITECTURE.md`. O README descreve a estrutura e o papel de cada área, sem citar ADR, spec nem código SDD. O ARCHITECTURE registra as dez guardas, os três papéis de pasta, o layout de `Internal/` e o porquê de cada um, citando ADR.

## Instrução

Criar `app/dotnet/README.md` e `app/dotnet/ARCHITECTURE.md` com o que as TASKs 001 a 020 entregaram.

## Arquivos a criar ou modificar

- `app/dotnet/README.md` — criar
- `app/dotnet/ARCHITECTURE.md` — criar

## Critério de aceite

Ter os dois arquivos, com o README sem `ADR-`, `FEAT-`, `TEST-`, `TASK-` nem `CA-`, e o ARCHITECTURE descrevendo as dez guardas e os três papéis.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes passando: Cenário 24
- [x] Sem regressões nos testes existentes
- [x] Task marcada como Concluída neste arquivo
