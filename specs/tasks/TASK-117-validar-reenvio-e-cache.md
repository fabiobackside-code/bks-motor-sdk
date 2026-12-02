---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-117: Validar o reenvio e o cache de ponta a ponta

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Validação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Verify — suíte
**Agente:** implementador
**Dependências:** TASK-116
**Status:** Pendente

---

## Contexto

A parte do reenvio e do cache fecha com a solução compilada e a suíte inteira verde. Regras todas da especificação de feature.

## Instrução

- `dotnet build --no-incremental` da solução e `dotnet test`, com as linhas que comprovam.
- Conferir a rastreabilidade da especificação de teste: todo critério com cenário verde ou inspeção registrada.
- Status da especificação de feature, da de teste, do índice e desta tarefa.

## Arquivos a criar ou modificar

- specs/features/FEAT-idempotencia-replay-cache.md — modificar o Status
- specs/tests/TEST-idempotencia-replay-cache.md — modificar o Status
- specs/tasks/INDEX-idempotencia-replay-cache.md — modificar o Status

## Critério de aceite

Build com `0 Aviso(s) · 0 Erro(s)`; suíte sem falha nem ignorado.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 28
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
