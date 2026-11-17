# Task — TASK-023: Testar a guarda de superfície aprovada

**Feature:** marco `F1` — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-022
**Status:** Concluída em 2026-10-28 — vermelho por falta do detector: `error CS0103: O nome "ApprovedSurfaceDetector" não existe no contexto atual`

---

## Contexto

A guarda de superfície aprovada confronta os membros públicos de `Bks.Engine`, por reflexão, com `PublicApi/Bks.Engine.publicapi.txt` e com o XML de documentação. Recusa membro fora da lista, linha sem membro e membro sem documentação (regra 19 da FEAT). A comparação é por conjunto. O detector não regrava a lista.

## Instrução

Escrever os três testes da guarda e os das bordas dela, em vermelho, antes do detector. As amostras são tipos em `Bks.Engine.Tests.Architecture.Samples`, com lista e XML de amostra em string no teste.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/ApprovedSurfaceTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Samples/` — acrescentar as amostras

## Critério de aceite

Ter os três testes da guarda e os de cada borda listada, todos falhando por falta do detector.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes escritos como teste, em vermelho: Cenários 8 e 25; E24 e E25
- [x] Os testes que já existiam seguem verdes
- [x] Task marcada como Concluída neste arquivo
