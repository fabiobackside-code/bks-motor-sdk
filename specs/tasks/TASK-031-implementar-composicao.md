# Task — TASK-031: Implementar a composição

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-030
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 127 · falhou: 0 · ignorados: 0`; um `.nupkg`. O ID da guarda bate com o XML do compilador nos 17 membros; o `value__` do enum saiu da superfície e o construtor de `BksEngineOptions` foi declarado e documentado

---

## Contexto

Os testes da TASK-030 estão vermelhos. Entram `BksEngineOptions`, `BksDatabase`, `BksCompositionException`, `BksEngineServiceCollectionExtensions.AddBksEngine` e `BksDiagnostics`, com os nomes da fonte e do medidor que a composição declara.

## Instrução

Implementar os tipos e o `AddBksEngine`, que valida as options, recusa a segunda chamada, registra as options como instância e declara a fonte e o medidor pelo registro do OpenTelemetry. Acrescentar as linhas dos membros à lista aprovada e virar os tipos para `entregue` no `VOCABULARIO.md`, acrescentando `BksEngineServiceCollectionExtensions` e `BksDiagnostics`. Confrontar o ID de documentação gerado pela guarda com o XML do compilador.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Hosting/` — criar os quatro tipos
- `app/dotnet/src/Bks.Engine/Diagnostics/BksDiagnostics.cs` — criar
- `app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt` — modificar
- `docs/canonical/VOCABULARIO.md` — modificar

## Critério de aceite

Fazer os testes da TASK-030 passarem, com as dez guardas verdes e o ID da lista igual ao do XML do compilador.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes passando: Cenários 4, 5 e 6
- [x] Sem regressões nos testes existentes
- [x] `README.md` e `ARCHITECTURE.md` de `app/dotnet/` atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
