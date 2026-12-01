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
**Status:** Pendente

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

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado (manualmente ou por teste)
- [ ] Cenários do `TEST-transacao-executor.md` correspondentes: 86
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
