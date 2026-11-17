# Task — TASK-033: Implementar o resultado e a porta de segredo

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-032
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 137 · falhou: 0 · ignorados: 0`; um `.nupkg`. O ID da guarda bate com o XML do compilador também nos genéricos. `IsReplay` fica para a FEAT de transação

---

## Contexto

Os testes da TASK-032 estão vermelhos. Entram `BksResult<T>`, `BksError`, `BksErrorType`, `BksErrorOrigin`, `IBksSecretProvider`, `BksSecret`, o repositório em memória interno e `AddBksSecretProvider<T>()`.

## Instrução

Implementar os tipos, registrar o repositório em memória no `AddBksEngine` e a troca encadeada. Atualizar a lista aprovada e o `VOCABULARIO.md`.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Sessions/Results/` — criar os quatro tipos
- `app/dotnet/src/Bks.Engine/Extensibility/` — criar a porta e o segredo
- `app/dotnet/src/Bks.Engine/Internal/Session/InMemorySecretProvider.cs` — criar
- `app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` — modificar
- `docs/canonical/VOCABULARIO.md` — modificar

## Critério de aceite

Fazer os testes da TASK-032 passarem, com as dez guardas verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes passando: Cenário 12, na parte do `BksSecret`; E4, E5 e E6 pela porta
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
