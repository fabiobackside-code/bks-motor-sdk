---
relacionada: [ADR-040, ADR-048, ADR-054]
---
# Task — TASK-108: Testar o código na função da chave e a origem gravada

**Feature:** reenvio e cache, `specs/features/FEAT-idempotencia-replay-cache.md`
**Test Spec:** `specs/tests/TEST-idempotencia-replay-cache.md`
**Índice:** `specs/tasks/INDEX-idempotencia-replay-cache.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Assert — leitura da chave
**Agente:** implementador
**Dependências:** TASK-107
**Status:** Concluída em 2026-12-02, na primeira tentativa do LOOP-4. O teste da função entrou em
`IdempotencyRoutineTests`; os da origem, em `KeyOriginTests`, novo, em vez de ampliar o `CompensationTests`.
Build com `0 Aviso(s) · 0 Erro(s)`; testes com `total: 667 · falhou: 4 · concluído com êxito: 663 ·
ignorados: 0`, todos os 4 novos:
- 1 da função: `column "transaction_code" does not exist`;
- 3 da origem: o erro gravado na chave e no `info_cancel` não tem `origin`.

---

## Contexto

A consulta da chave passa a devolver o código da transação, e o erro gravado passa a levar a origem. Regras 14, 29, 39, 40 da especificação de feature.

## Instrução

- **Cenário 11:** a `bks.fcn_idempotency` devolve `transaction_code` na chave concluída e nulo na ausente.
- **Cenário 9:** o `error` da chave recusada antes do commit do `Execute` e o erro do `info_cancel` e da chave compensada têm `origin`.
- Ajustar o teste do esquema SQL que confere as colunas de retorno da função.

## Arquivos a criar ou modificar

- app/dotnet/tests/Bks.Engine.Tests/Sql/IdempotencyFunctionTests.cs — modificar ou criar, conforme o teste existente da função
- app/dotnet/tests/Bks.Engine.Tests/Internal/Pipeline/CompensationTests.cs — modificar

## Critério de aceite

Os testes novos falham: a função não devolve o código, e o erro gravado não tem `origin`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado
- [x] Cenários da especificação de teste correspondentes: 9, 11
- [x] Os testes que já existiam seguem verdes, exceto o vermelho previsto
- [x] Nenhum pacote NuGet novo
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo, com build e testes
