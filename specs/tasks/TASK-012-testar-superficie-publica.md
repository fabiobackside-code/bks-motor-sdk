# Task — TASK-012: Testar a guarda de superfície pública

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-005
**Status:** Concluída em 2026-10-28 — vermelho por falta do detector: `error CS0103: O nome "PublicSurfaceDetector" não existe no contexto atual`

---

## Contexto

A guarda de superfície pública é um detector estático mais três testes: nenhuma violação no código real, detecta a violação plantada, aceita o legítimo. Por reflexão, nos tipos exportados de `Bks.Engine`: recusa namespace fora das seis áreas públicas, namespace `Internal.*`, tipo sem prefixo `Bks`, interface sem prefixo `IBks` (ADR-038), membro público com `byte[]`, `System.Security.Cryptography.*` ou tipo de transporte ou de driver. O teste "nenhuma violação" exclui `Bks.Engine.Tests.Architecture.Samples`.

## Instrução

Escrever os três testes da guarda de superfície pública e os testes das bordas dela, em vermelho, antes do detector.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/PublicSurfaceTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Samples/` — criar as amostras de reflexão, se a guarda for de reflexão

## Critério de aceite

Ter os três testes da guarda de superfície pública e os de cada borda listada, todos falhando por falta do detector.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes escritos como teste, em vermelho: Cenários 8, 13 e 15; E1, E3, E10, E11, E12 e E23
- [x] Os testes que já existiam seguem verdes
- [x] Task marcada como Concluída neste arquivo
