---
relacionada: [ADR-039]
---
# Task — TASK-144: Tirar a option `ExecutionTimeout`

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — composição
**Agente:** implementador
**Dependências:** nenhuma
**Status:** Concluída em 2026-12-10

---

## Contexto

A option está sem efeito desde a 4c-2: o tempo limite é o `timeout_seconds` do catálogo, por código. Ela sai antes de qualquer comportamento novo, sozinha e com a suíte verde. Regra 42 da especificação de feature.

## Instrução

- `BksEngineOptions` perde a propriedade `ExecutionTimeout`.
- A validação da composição deixa de conferi-la.
- Os testes das options e da composição que a citam são reescritos sem ela.
- O README do motor tira a linha da tabela de options.
- A lista aprovada em `PublicApi/` perde o membro.

## Arquivos a criar ou modificar

- app/dotnet/src/Bks.Engine/Hosting/BksEngineOptions.cs — modificar
- app/dotnet/src/Bks.Engine/Hosting/BksEngineServiceCollectionExtensions.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Hosting/AddBksEngineTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/Hosting/BksEngineOptionsTests.cs — modificar
- app/dotnet/tests/Bks.Engine.Tests/PublicApi/Bks.Engine.publicapi.txt — modificar
- app/dotnet/README.md — modificar

## Critério de aceite

Nenhuma ocorrência de `ExecutionTimeout` em `src/`, nos testes e no README; a suíte inteira fica verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 25
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

Primeira tentativa. A propriedade saiu de `BksEngineOptions`, com o `using System` que só ela usava, e a
validação da composição deixou de conferi-la. Os dois casos do teorema de options inválidas e a asserção do
padrão saíram dos testes, a linha saiu da lista aprovada em `PublicApi/` e da tabela de options do README do
motor. Nenhuma ocorrência de `ExecutionTimeout` sobra em `app/`; o canônico ainda a cita, para o
`/bks:canonize`.

O total de testes caiu de 897 para 895 pelos dois casos removidos do teorema.

Ambiente: o pipe padrão `docker_engine` respondeu com erro 500, e os 380 testes que sobem o PostgreSQL
caíram na fixture. Com `DOCKER_HOST=npipe://./pipe/dockerDesktopLinuxEngine`, o pipe do contexto
`desktop-linux` que o CLI usa, a suíte rodou inteira.

- build: `dotnet build --no-incremental` com `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 895 · falhou: 0 · concluído com êxito: 895 · ignorados: 0`
