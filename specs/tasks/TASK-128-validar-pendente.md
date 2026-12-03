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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 25
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
