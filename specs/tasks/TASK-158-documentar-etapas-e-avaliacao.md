---
relacionada: [ADR-030, ADR-044]
---
# Task — TASK-158: Documentar as etapas, o estorno automático e a avaliação

**Feature:** validar, pós-processar e avaliar, `specs/features/FEAT-validacao-posprocessamento-avaliacao.md`
**Test Spec:** `specs/tests/TEST-validacao-posprocessamento-avaliacao.md`
**Índice:** `specs/tasks/INDEX-validacao-posprocessamento-avaliacao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Document — README e ARCHITECTURE
**Agente:** documentador
**Dependências:** TASK-157
**Status:** Pendente

---

## Contexto

`README.md` e `ARCHITECTURE.md` são item de pronto. Regras 14, 27, 43 e 47.

## Instrução

- README do motor: as duas etapas, o registro, a criticidade e quem a revisa, a decisão da pendente pelo pós, a avaliação, a falha depois da confirmação e a falta de garantia de término do não crítico.
- ARCHITECTURE do motor: a ordem das etapas por rota, o estorno automático pelo `Cancel` com o estado esperado, a reconclusão da chave, os códigos `40014` e `50205` e a tabela de saltos.
- README do SQL: os dois ramos do `Cancel` no template e a reconclusão explícita.
- A guarda de escrita e o orçamento de comentário com 0 achado.

## Arquivos a criar ou modificar

- app/dotnet/README.md — modificar
- app/dotnet/ARCHITECTURE.md — modificar
- app/sql/README.md — modificar

## Critério de aceite

Os documentos cobrem o que o cenário 31 pede; a guarda de escrita e o orçamento de comentário passam.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 31, na inspeção
- [ ] Os testes que já existiam seguem verdes
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
