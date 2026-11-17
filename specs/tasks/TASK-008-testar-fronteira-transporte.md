# Task — TASK-008: Testar a guarda de fronteira de transporte

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-005
**Status:** Concluída em 2026-10-28 — vermelho por falta do detector: `error CS0103: O nome "TransportBoundaryDetector" não existe no contexto atual`

---

## Contexto

A guarda de fronteira de transporte é um detector estático mais três testes: nenhuma violação no código real, detecta a violação plantada, aceita o legítimo. Recusa `System.Net.Http` e `Microsoft.AspNetCore.*` em qualquer pasta; driver de banco fora da pasta do adaptador; `Bks.Engine.Internal.Database.*` fora de `Internal/Database/**` e `Hosting/**`. Aceita `OpenTelemetry.Exporter.*` só em `Hosting/**`. Vale para `using static` e alias. Só `src/Bks.Engine/` é inspecionado (ADR-037).

## Instrução

Escrever os três testes da guarda de fronteira de transporte e os testes das bordas dela, em vermelho, antes do detector.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/TransportBoundaryTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Samples/` — criar as amostras de reflexão, se a guarda for de reflexão

## Critério de aceite

Ter os três testes da guarda de fronteira de transporte e os de cada borda listada, todos falhando por falta do detector.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes escritos como teste, em vermelho: Cenários 8, 10, 12 e 14; E1, E15, E16, E19, E20 e E22
- [x] Os testes que já existiam seguem verdes
- [x] Task marcada como Concluída neste arquivo
