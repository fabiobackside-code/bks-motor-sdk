# Task — TASK-034: Testar a abertura da sessão

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [TXC]
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-033
**Status:** Concluída em 2026-10-28 — vermelho por falta dos tipos: `error CS0246: O nome do tipo ou do namespace "BksIdentity" não pode ser encontrado`, e o mesmo em `BksRequestHeader`, `IBksIdentityResolver`, `IBksReferenceDateProvider` e `IBksSession`; 45 casos escritos

---

## Contexto

A abertura é a cascata de oito passos da regra 9 da FEAT; o primeiro passo que recusa encerra, com o par técnico + reportável, e o escopo é descartado. Nenhum teste abre conexão.

## Instrução

Escrever, em vermelho, os testes da cascata, da identidade, da política do PostgreSQL, da data, da falha inesperada, das portas `Scoped` e do descarte, com espiões e adaptadores de teste.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Sessions/SessionTestKit.cs` — criar: opções, cabeçalho e asserção do par
- `app/dotnet/tests/Bks.Engine.Tests/Sessions/TestAdapters.cs` — criar: espiões e adaptadores de teste
- `app/dotnet/tests/Bks.Engine.Tests/Sessions/SessionOpenTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Sessions/IdentityTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Sessions/ConnectionPolicyTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Sessions/SessionScopeTests.cs` — criar

## Critério de aceite

Ter os testes de cada cenário e borda listados falhando por falta dos tipos.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes escritos como teste, em vermelho: Cenários 3, 7 a 11 e 13 a 17; E1 a E5 e E7 a E15, sem a parte de telemetria
- [x] Os testes que já existiam seguem verdes até estes arquivos entrarem: `total: 137 · falhou: 0`; com eles, a suíte não compila até a TASK-035
- [x] Task marcada como Concluída neste arquivo
