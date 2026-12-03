---
relacionada: [ADR-042]
---
# Task — TASK-128: Validar o pendente e a decisão de ponta a ponta

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Validação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — entrega
**Agente:** implementador
**Dependências:** TASK-127
**Status:** Concluída em 2026-12-03, na primeira tentativa do LOOP-4

---

## Contexto

O fechamento da 4c-1.

## Instrução

- `dotnet build --no-incremental` e `dotnet test` da solução, com as linhas que comprovam.
- Status da especificação de feature, da especificação de teste e deste índice.

## Arquivos a criar ou modificar

- specs/features/FEAT-pendente-decisao.md — modificar
- specs/tests/TEST-pendente-decisao.md — modificar
- specs/tasks/INDEX-pendente-decisao.md — modificar

## Critério de aceite

Build com `0 Aviso(s) · 0 Erro(s)`; suíte verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 25
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

- `dotnet build Bks.Engine.slnx --no-incremental`: `0 Aviso(s)` e `0 Erro(s)`
- `dotnet test Bks.Engine.slnx`: `total: 786 · falhou: 0 · concluído com êxito: 786 · ignorados: 0`

Os 711 testes anteriores seguem verdes, menos os reescritos pela regra 39: o da chave aguardando, na TASK-122, e
os dois do esquema SQL sobre o `Cancel` da linha confirmada, na TASK-125. A FEAT, o TEST e o índice passaram a
concluídos.
