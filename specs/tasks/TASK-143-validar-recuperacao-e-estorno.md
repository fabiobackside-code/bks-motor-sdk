---
relacionada: [ADR-003, ADR-049]
---
# Task — TASK-143: Validar a 4c-2 de ponta a ponta

**Feature:** recuperar, encerrar e estornar, `specs/features/FEAT-recuperacao-estorno.md`
**Test Spec:** `specs/tests/TEST-recuperacao-estorno.md`
**Índice:** `specs/tasks/INDEX-recuperacao-estorno.md`
**Projeto:** bks-motor-sdk
**Tipo:** Validação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — entrega
**Agente:** testador
**Dependências:** TASK-142
**Status:** Pendente

---

## Contexto

O fechamento da 4c-2: build sem cache, suíte inteira e status dos documentos. Critérios `CA-25` e `CA-26`.

## Instrução

- `dotnet build --no-incremental` e `dotnet test` na solução; colar as duas linhas de resumo.
- Conferir cada critério `CA-01` a `CA-26` contra o cenário que o cobre, pela rastreabilidade da especificação de teste.
- Marcar como concluídos a especificação de feature, a de teste e o índice, com a data, o build e os testes.

## Arquivos a criar ou modificar

- specs/features/FEAT-recuperacao-estorno.md — Status
- specs/tests/TEST-recuperacao-estorno.md — Status
- specs/tasks/INDEX-recuperacao-estorno.md — Status

## Critério de aceite

Build com `0 Aviso(s) · 0 Erro(s)`; suíte verde, com os 786 testes anteriores passando, menos os
reescritos pela regra 43 e os ajustados pela regra 45; os 26 critérios conferidos.

## Definição de pronto

- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 25
- [ ] FEAT, TEST e índice com o Status de concluído
- [ ] Task marcada como Concluída neste arquivo, com build e testes
