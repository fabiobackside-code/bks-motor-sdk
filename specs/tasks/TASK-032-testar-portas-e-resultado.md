# Task — TASK-032: Testar o resultado e a porta de segredo

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-031
**Status:** Concluída em 2026-10-28 — vermelho por falta dos tipos: `error CS0234: O nome de tipo ou namespace "Results" não existe no namespace "Bks.Engine.Sessions"` e `CS0246` em `BksResult<>`, `BksSecret` e `IBksSecretProvider`; 10 testes escritos

---

## Contexto

`BksSecret` não revela o valor no texto. A porta de segredo padrão é o repositório em memória, preenchido com `Secrets`, e a troca é por `AddBksSecretProvider<T>()` (regras 6, 17 a 19 da FEAT).

## Instrução

Escrever, em vermelho, os testes de `BksSecret`, de `GetSecretAsync` e `GetConnectionStringAsync` pelo contêiner, e da troca da porta.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Extensibility/BksSecretTests.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/Extensibility/SecretProviderTests.cs` — criar

## Critério de aceite

Ter os testes listados falhando por falta dos tipos.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes escritos como teste, em vermelho: Cenário 12, na parte do `BksSecret`; E4, E5 e E6 pela porta
- [x] Os testes que já existiam seguem verdes até estes arquivos entrarem: `total: 127 · falhou: 0`; com eles, a suíte não compila até a TASK-033
- [x] Task marcada como Concluída neste arquivo
