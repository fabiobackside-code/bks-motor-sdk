# Task — TASK-016: Testar a guarda de orçamento de comentário

**Feature:** F1.1 — guardas de arquitetura
**Test Spec:** `specs/tests/TEST-guardas-de-arquitetura.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-005
**Status:** Concluída em 2026-10-28 — vermelho por falta do detector: `error CS0103: O nome "CommentBudgetDetector" não existe no contexto atual`

---

## Contexto

A guarda de orçamento de comentário é um detector estático mais três testes: nenhuma violação no código real, detecta a violação plantada, aceita o legítimo. Nas linhas `//` e `///` dos `.cs` de `src/`: recusa bloco acima de 5 linhas, as seis marcas de severidade, ponteiro para documento e código de spec. Bloco é sequência de linhas de comentário depois de espaço; linha em branco ou de código fecha o bloco; string literal não é comentário. As listas de marca, ponteiro e código de spec moram no detector (regra 11).

## Instrução

Escrever os três testes da guarda de orçamento de comentário e os testes das bordas dela, em vermelho, antes do detector.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Architecture/CommentBudgetTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Architecture/Samples/` — criar as amostras de reflexão, se a guarda for de reflexão

## Critério de aceite

Ter os três testes da guarda de orçamento de comentário e os de cada borda listada, todos falhando por falta do detector.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-guardas-de-arquitetura.md` correspondentes escritos como teste, em vermelho: Cenários 8 e 19; E1, E4, E5, E6, E7, E8 e E21
- [x] Os testes que já existiam seguem verdes
- [x] Task marcada como Concluída neste arquivo
