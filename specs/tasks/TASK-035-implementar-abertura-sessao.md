# Task — TASK-035: Implementar a abertura da sessão

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [TXC]
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-034
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 182 · falhou: 0 · ignorados: 0`; um `.nupkg`; método mais longo com 20 linhas. Os testes da TASK-034 ganharam o `using` de `Bks.Engine.Hosting` e o token do teste, que o analisador `xUnit1051` exige; o que afirmam não mudou

---

## Contexto

Os testes da TASK-034 estão vermelhos. Entram `BksRequestHeader`, `BksIdentity`, `IBksSession`, `IBksSessionFactory`, `IBksIdentityResolver`, `IBksReferenceDateProvider`, as trocas `AddBksIdentityResolver<T>()` e `AddBksReferenceDateProvider<T>()`, e os internos: a fábrica, a sessão, o contexto da abertura, o host confiável e a política do PostgreSQL.

## Instrução

Implementar a cascata como passos curtos sobre o contexto da abertura, sem método acima de 30 linhas. Atualizar a lista aprovada e o `VOCABULARIO.md`.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Sessions/` — criar os quatro tipos
- `app/dotnet/src/Bks.Engine/Extensibility/` — criar as duas portas
- `app/dotnet/src/Bks.Engine/Internal/Session/` — criar os internos
- `app/dotnet/src/Bks.Engine/Internal/Database/PostgreSql/PostgreSqlConnectionPolicy.cs` — criar
- `app/dotnet/src/Bks.Engine/Internal/Ports/` — criar a porta interna de escopo e a de política de conexão
- `app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.ContainerScope.cs` — criar o adaptador do contêiner
- `app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs` — modificar
- `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` — modificar
- `docs/canonical/VOCABULARIO.md` — modificar

## Critério de aceite

Fazer os testes da TASK-034 passarem, com as dez guardas verdes.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes passando: Cenários 3, 7 a 11 e 13 a 17; E1 a E5 e E7 a E15, sem a parte de telemetria
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
