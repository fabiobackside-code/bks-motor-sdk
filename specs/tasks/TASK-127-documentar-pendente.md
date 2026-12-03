---
relacionada: [ADR-019, ADR-042]
---
# Task — TASK-127: Documentar o pendente e a decisão

**Feature:** executar agora, decidir depois, `specs/features/FEAT-pendente-decisao.md`
**Test Spec:** `specs/tests/TEST-pendente-decisao.md`
**Índice:** `specs/tasks/INDEX-pendente-decisao.md`
**Projeto:** bks-motor-sdk
**Tipo:** Documentação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Explain — documentação
**Agente:** documentador
**Dependências:** TASK-126
**Status:** Pendente

---

## Contexto

`README.md` e `ARCHITECTURE.md` são item de pronto. Regras 1 a 35.

## Instrução

- `README.md` do motor: as três rotas, o `BksPendingKey`, o `rehydrate` e os códigos novos, com exemplo.
- `ARCHITECTURE.md`: o modo no núcleo, a decisão, a tabela de aceitação, a chave em 4, a recusa da etapa 1, a tabela de códigos e a de saltos.
- A guarda de escrita sem achados nos arquivos tocados.

## Arquivos a criar ou modificar

- app/dotnet/README.md — modificar
- app/dotnet/ARCHITECTURE.md — modificar

## Critério de aceite

A inspeção do cenário 25 passa; a guarda de escrita não acha nada.

## Definição de pronto

- [ ] Código criado/modificado conforme instrução
- [ ] Critério de aceite verificado
- [ ] Cenários da especificação de teste correspondentes: 25, na inspeção
- [ ] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [ ] Nenhum pacote NuGet novo
- [ ] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [ ] Task marcada como Concluída neste arquivo, com build e testes
