# Task — TASK-018: Testar a guarda de vocabulário

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-005
**Status:** Concluída em 2026-10-28 — vermelho por falta do detector: `error CS0103: O nome "VocabularyDetector" não existe no contexto atual`

---

## Contexto

A guarda de vocabulário é um detector estático mais três testes: nenhuma violação no código real, detecta a violação plantada, aceita o legítimo. Por reflexão, contra `VOCABULARIO.md`: recusa tipo público ausente do dicionário, linha `entregue` sem tipo, linha `planejado` com tipo já no código e tipo no namespace errado. Normaliza a aridade genérica (`` BksResult`1 `` = `BksResult<T>`).

## Instrução

Escrever os três testes da guarda de vocabulário e os testes das bordas dela, em vermelho, antes do detector.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/VocabularyTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Samples/` — criar as amostras de reflexão, se a guarda for de reflexão

## Critério de aceite

Ter os três testes da guarda de vocabulário e os de cada borda listada, todos falhando por falta do detector.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes escritos como teste, em vermelho: Cenários 8 e 21; E1 e E9
- [x] Os testes que já existiam seguem verdes
- [x] Task marcada como Concluída neste arquivo
