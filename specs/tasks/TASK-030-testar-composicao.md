# Task — TASK-030: Testar a composição

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-029
**Status:** Concluída em 2026-10-28 — vermelho por falta dos tipos: `error CS0234: O nome de tipo ou namespace "Hosting" não existe no namespace "Bks.Engine"` e `CS0246` em `BksEngineOptions`; 14 casos escritos

---

## Contexto

A composição recebe as options prontas, valida na hora e recusa com `BksCompositionException` nomeando a propriedade (regras 1 a 4 da FEAT). Não cria provider de telemetria.

## Instrução

Escrever, em vermelho, os testes das options, da validação, da segunda chamada e da ausência de provider, com o contêiner concreto do teste.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Hosting/BksEngineOptionsTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Hosting/AddBksEngineTests.cs` — criar

## Critério de aceite

Ter um teste por linha da tabela do cenário 4, um para a segunda chamada, um para os padrões e um para os providers, todos falhando por falta dos tipos.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes escritos como teste, em vermelho: Cenários 4, 5 e 6
- [x] Os testes que já existiam seguem verdes até este arquivo entrar: `total: 112 · falhou: 0`; com ele, a suíte não compila até a TASK-031
- [x] Task marcada como Concluída neste arquivo
