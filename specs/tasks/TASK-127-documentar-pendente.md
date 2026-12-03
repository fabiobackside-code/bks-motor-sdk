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
**Status:** Concluída em 2026-12-03, na primeira tentativa do LOOP-4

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

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 25, na inspeção
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes

## Resultado

O `ARCHITECTURE.md` ganhou os sete códigos na tabela, o modo no núcleo, e a chave em 4 passou a reenviar a saída
do `Execute` nas duas tabelas que ainda a recusavam com `40010`. A decisão, a tabela de aceitação, a recusa da
etapa 1 e a tabela de saltos entraram na TASK-125. O `README.md` corrigiu o reenvio da chave aguardando decisão
e completou a tabela da decisão com `60704` e `40011`. O NSU ganhou a definição no primeiro uso dos três
documentos que a guarda apontou.

- guarda de escrita: `0 achado(s) em 4 arquivo(s)`
- build `--no-incremental`: `0 Aviso(s) · 0 Erro(s)`
- testes: `total: 786 · falhou: 0 · ignorados: 0`
