---
relacionada: [ADR-021]
---
# Task — TASK-103: Traduzir os comentários da suíte

**Feature:** emenda da 4a — correções antes da 4b
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Índice:** `specs/tasks/INDEX-correcoes-4a.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-098 e TASK-102
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4. Traduzidas 173 linhas de comentário
em 37 arquivos de `tests/Bks.Engine.Tests/`, todas de uma linha só, `///` ou `//`: 171 mudaram de texto e
duas, `Task.` e `ValueTask.`, ficaram iguais. A conferência foi por varredura das linhas de comentário
sem marcador de português e, depois, sem palavra comum do inglês; o `bks_test.sql` já estava em
português. Nenhum nome de teste, mensagem de detector ou código mudou. Build com `0 Aviso(s) · 0 Erro(s)`;
testes com `total: 644 · falhou: 0 · ignorados: 0`.

---

## Contexto

A suíte tem 151 linhas de comentário em inglês, em 36 arquivos de `tests/Bks.Engine.Tests/`, contra a regra do autor de documentação em português. Os testes da 4b em diante copiam o que encontram. Regra 101 da especificação de feature (FEAT).

## Instrução

- Traduzir para o português, com acentuação, todo comentário em inglês da suíte, inclusive os escritos nesta emenda.
- Não mudar nomes de teste, mensagens de detector nem código.
- Respeitar a guarda de orçamento de comentário: até 5 linhas por bloco, sem marca de severidade e sem ponteiro.

## Arquivos a criar ou modificar

- os arquivos de `app/dotnet/tests/Bks.Engine.Tests/` com comentário em inglês — modificar

## Critério de aceite

O cenário 86 passa por inspeção, e a suíte segue verde.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes: 86
- [x] Os testes que já existiam seguem verdes
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
