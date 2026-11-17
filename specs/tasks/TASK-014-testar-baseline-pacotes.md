# Task — TASK-014: Testar a guarda de baseline de pacotes

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-005
**Status:** Concluída em 2026-10-28 — vermelho por falta do detector: `error CS0103: O nome "PackageBaselineDetector" não existe no contexto atual`

---

## Contexto

A guarda de baseline de pacotes é um detector estático mais três testes: nenhuma violação no código real, detecta a violação plantada, aceita o legítimo. Lê os `PackageReference` de cada `.csproj` e recusa pacote fora da lista do projeto em `PACOTES.md`, ou em versão diferente da escrita lá. Amostras de `.csproj` ficam em string.

## Instrução

Escrever os três testes da guarda de baseline de pacotes e os testes das bordas dela, em vermelho, antes do detector.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/PackageBaselineTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Samples/` — criar as amostras de reflexão, se a guarda for de reflexão

## Critério de aceite

Ter os três testes da guarda de baseline de pacotes e os de cada borda listada, todos falhando por falta do detector.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes escritos como teste, em vermelho: Cenários 8, 17 e 18; E1, E17 e E18
- [x] Os testes que já existiam seguem verdes
- [x] Task marcada como Concluída neste arquivo
