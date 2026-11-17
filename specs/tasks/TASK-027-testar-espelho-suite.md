# Task — TASK-027: Testar a guarda de espelho da suíte

**Feature:** marco `F1` — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-022
**Status:** Concluída em 2026-10-28 — vermelho por falta do detector: `error CS0117: "SourceTree" não contém uma definição para "ReadFolders"` e `CS0103` em `SuiteMirrorDetector`

---

## Contexto

A guarda de espelho da suíte recusa pasta de `tests/Bks.Engine.Tests/Internal/` sem a pasta par em `src/Bks.Engine/Internal/` (regra 8 da FEAT). Sem `Internal/` de teste, passa.

## Instrução

Escrever os três testes da guarda e os das bordas dela, em vermelho, antes do detector. As amostras são listas de caminhos relativos em string no teste.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/SuiteMirrorTests.cs` — criar

## Critério de aceite

Ter os três testes da guarda e os de cada borda listada, todos falhando por falta do detector.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes escritos como teste, em vermelho: Cenários 8 e 27; E28 e E29
- [x] Os testes que já existiam seguem verdes
- [x] Task marcada como Concluída neste arquivo
