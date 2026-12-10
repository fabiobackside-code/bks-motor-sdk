---
relacionada: [ADR-030, ADR-044]
---
# Task — TASK-159: Validar a 4d de ponta a ponta

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Validação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — critérios de aceite
**Agente:** testador
**Dependências:** TASK-158
**Status:** Pendente

---

## Contexto

Fecha a 4d conferindo cada critério de aceite contra a suíte ou a inspeção.

## Instrução

- `dotnet build` sem cache e `dotnet test`, com a saída colada.
- Para cada critério de `CA-01` a `CA-31`: implementado, parcial ou não implementado, com o teste ou a inspeção que o prova.
- Marcar a especificação de feature, a de teste e este índice como concluídos, com build e testes.

## Arquivos a criar ou modificar

- specs/features/FEAT-validacao-posprocessamento-avaliacao.md — Status
- specs/tests/TEST-validacao-posprocessamento-avaliacao.md — Status
- specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md — Status

## Critério de aceite

Build com `0 Aviso(s) · 0 Erro(s)`, suíte verde e os 31 critérios implementados.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 30, e a conferência de todos
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
