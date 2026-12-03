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
**Status:** Concluída em 2026-12-03. `dotnet build Bks.Engine.slnx --no-incremental` com
`0 Aviso(s) · 0 Erro(s)`; `dotnet test` com `total: 711 · falhou: 0 · concluído com êxito: 711 ·
ignorados: 0`. Rastreabilidade conferida: os critérios `CA-01` a `CA-31` têm cenário verde ou inspeção
registrada. Os cenários 1 a 27 foram cobertos pelas TASKs 106 a 116, e o 28 por esta validação.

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 28
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
