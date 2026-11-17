# Task — TASK-038: Criar a API de exemplo

**Feature:** marco `F1` — composição e sessão
**Test Spec:** `specs/tests/TEST-composicao-e-sessao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-037
**Status:** Concluída em 2026-10-28, na primeira tentativa do LOOP-4 — `0 Aviso(s)`, `0 Erro(s)`; `total: 188 · falhou: 0`; `dotnet pack Bks.Engine.slnx` gera só `Bks.Engine.1.0.0.nupkg`. Com a string em user-secrets, as nove chamadas do `.http` deram `wallet`, `gym` e `clinic`: `204`, `401` sem `X-User-Id`, `400` sem `X-Device-Id`; o corpo da falha leva só o reportável `60999`

---

## Contexto

A API de exemplo é Minimal API na solution, só para teste manual, fora do pacote, com os grupos `/wallet`, `/gym` e `/clinic` (regras 24 a 28 da FEAT).

## Instrução

Criar o projeto, o `appsettings.json` só com `TenantId` e `ConnectionSecretName`, o `POST /{grupo}/session` de cada grupo, o mapeamento de `Type` para status e o `.http`. Subir com a string em user-secrets e executar o `.http`.

## Arquivos a criar ou modificar

- `app/dotnet/samples/Bks.Engine.Sample.Api/` — criar
- `app/dotnet/Bks.Engine.slnx` — modificar

## Critério de aceite

Build e testes verdes; `dotnet pack` gera só `Bks.Engine`; as chamadas do `.http` devolvem `204`, `401` e `400` como o cenário 20 manda.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-composicao-e-sessao.md` correspondentes passando: Cenários 1 e 20
- [x] Sem regressões nos testes existentes
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
