# Task — TASK-025: Testar a guarda de tipo interno no lugar

**Feature:** marco `F1` — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-022
**Status:** Concluída em 2026-10-28 — vermelho por falta do detector: `error CS0103: O nome "InternalPlacementDetector" não existe no contexto atual`

---

## Contexto

A guarda de tipo interno no lugar recusa tipo `internal` de topo de `Bks.Engine` fora de `Bks.Engine.Internal.*` (regra 8 da FEAT). Tipo gerado pelo compilador e tipo aninhado não contam.

## Instrução

Escrever os três testes da guarda e os das bordas dela, em vermelho, antes do detector. As amostras são tipos `internal` do assembly de teste em namespaces de amostra.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/InternalPlacementTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Samples/` — acrescentar as amostras

## Critério de aceite

Ter os três testes da guarda e os de cada borda listada, todos falhando por falta do detector.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes escritos como teste, em vermelho: Cenários 8 e 26; E26 e E27
- [x] Os testes que já existiam seguem verdes
- [x] Task marcada como Concluída neste arquivo
