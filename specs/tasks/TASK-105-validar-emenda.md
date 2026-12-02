---
relacionada: [ADR-041]
---
# Task — TASK-105: Validar a emenda de ponta a ponta

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Validação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** validador
**Dependências:** TASK-104
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4. Com o Docker no ar, um build sem
cache, `--no-incremental`, deu `0 Aviso(s) · 0 Erro(s)`, e o `dotnet test` deu
`total: 644 · falhou: 0 · concluído com êxito: 644 · ignorados: 0`. Cada cenário de 67 a 96 e cada
borda de `E21` a `E27` está nas DoDs das TASKs 088 a 104: testes nas 088, 089, 091, 093, 095, 097, 099 e
101, e inspeção nas 103 e 104, para os cenários 86 e 87 e as notas do 88. A lista aprovada tem
`BksErrorOrigin.Application`, `BksActionMessage.From``1` e o `BksErrorCodes` com as 35 constantes, sem
o `From(System.Object)`. O `VOCABULARIO.md` traz o `BksErrorCodes` como entregue. O caminho salto a salto
do `ARCHITECTURE.md` é o que o `ExecutionPathTests`, verde, captura no código.

---

## Contexto

Fecha a emenda da 4a antes da 4b.

## Instrução

- Rodar `dotnet build Bks.Engine.slnx` e `dotnet test Bks.Engine.slnx`, com o Docker no ar.
- Conferir que cada cenário de 67 a 96 e cada borda de `E21` a `E27` têm teste verde ou inspeção registrada.
- Conferir a superfície aprovada com `Application`, `From<T>` e `BksErrorCodes`, e o caminho salto a salto do `ARCHITECTURE.md` contra o código.
- Atualizar o Status da especificação de feature e da de teste para concluídos, com a contagem de testes.

## Arquivos a criar ou modificar

- specs/features/FEAT-transacao-executor.md e specs/tests/TEST-transacao-executor.md — modificar, só o Status

## Critério de aceite

`dotnet build` com `0 Aviso(s) · 0 Erro(s)` e `dotnet test` com `falhou: 0 · ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: todos da emenda, 67 a 96
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
