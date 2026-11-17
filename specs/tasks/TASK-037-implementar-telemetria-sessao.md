# Task — TASK-037: Implementar a telemetria da sessão

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [TXC]
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-036
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 188 · falhou: 0 · ignorados: 0`; um `.nupkg`; método mais longo com 20 linhas. Os nomes de span e de atributo ficam internos, em `SessionTelemetry`

---

## Contexto

Os testes da TASK-036 estão vermelhos. A fonte e o medidor ficam no motor, com os nomes de `BksDiagnostics`.

## Instrução

Instrumentar a abertura: o span da abertura inteira, o filho da ida à porta de segredo e o histograma em segundos, com o span marcado em erro na falha.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Internal/Session/` — modificar
- `app/dotnet/src/Bks.Engine/Internal/Session/SessionTelemetry.cs` — criar; `BksDiagnostics` não mudou

## Critério de aceite

Fazer os testes da TASK-036 passarem, com as dez guardas verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes passando: Cenários 12, na parte de span e métrica, 18 e 19; E7 e E8, na parte de telemetria
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
