# Task — TASK-039: Documentar a composição e a sessão

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-038
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `writing_guard`: `0 achado(s) em 3 arquivo(s)`; nenhum código de spec nos dois README; `0 Aviso(s)`, `total: 188 · falhou: 0 · ignorados: 0`; um `.nupkg`

---

## Contexto

O README e o ARCHITECTURE de `app/dotnet/` e o README da API de exemplo fecham a FEAT (regra 29 e `CA-27` a `CA-29`).

## Instrução

Consolidar o README do componente, separando motor e exemplo, com a composição e a abertura em Minimal API e em Worker; escrever o roteiro de ambiente da API de exemplo; trazer ao ARCHITECTURE a cascata salto a salto, os códigos da sessão e a razão das options prontas.

## Arquivos a criar ou modificar

- `app/dotnet/README.md` — modificar
- `app/dotnet/ARCHITECTURE.md` — modificar
- `app/dotnet/samples/Bks.Engine.Sample.Api/README.md` — criar

## Critério de aceite

Os três arquivos sem código de spec nos README e com o `writing_guard` sem achado; build e testes verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes passando: Cenários 2 e 21
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
