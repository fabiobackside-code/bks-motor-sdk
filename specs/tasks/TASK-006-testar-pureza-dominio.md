# Task — TASK-006: Testar a guarda de pureza de domínio

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-022
**Status:** Concluída em 2026-10-28 — vermelho por falta do detector: `error CS0103: O nome "DomainPurityDetector" não existe no contexto atual`

---

## Contexto

A guarda de pureza de domínio é um detector estático mais três testes: nenhuma violação no código real, detecta a violação plantada, aceita o legítimo. Recusa `using` fora da lista do papel da pasta (regra 7 da FEAT): o código que executa transação só usa `System.*`, `JsonSchema.Net` e `Bks.Engine.*` menos `Internal.Database.*`; `Hosting/` acrescenta `OpenTelemetry.*`, `Microsoft.Extensions.*` e `Internal.Database.*`; o adaptador PostgreSQL acrescenta o driver. Não há papel de cache: `Microsoft.Extensions.Caching.Distributed` é recusado em qualquer pasta (cenário 11, refeito em 2026-10-28). Os papéis vêm do leitor. Só `src/Bks.Engine/` é inspecionado (ADR-037).

## Instrução

Escrever os três testes da guarda de pureza de domínio e os testes das bordas dela, em vermelho, antes do detector.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/DomainPurityTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Samples/` — criar as amostras de reflexão, se a guarda for de reflexão

## Critério de aceite

Ter os três testes da guarda de pureza de domínio e os de cada borda listada, todos falhando por falta do detector.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes escritos como teste, em vermelho: Cenários 8, 9 e 11; E1 e E22
- [x] Os testes que já existiam seguem verdes
- [x] Task marcada como Concluída neste arquivo
