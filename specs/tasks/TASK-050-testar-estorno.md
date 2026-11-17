---
relacionada: [ADR-049, ADR-052]
---
# Task — TASK-050: Testar a marca e o desfazer do estorno

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-049
**Status:** Concluída em 2026-11-17, na tentativa 1 do LOOP-4

---

## Contexto

A `bks.spx_reverse_transaction` marca a original no `Execute` do estorno e desfaz a marca no `Cancel` dele, com `p_undo` (regra 16 da FEAT (especificação de feature) do esquema). As cinco recusas saem em `p_error` com `type` `Business`, o código do motivo e `source` `bks.spx_reverse_transaction`, sem exceção e sem mudar nada. A marca grava `reversed_at` e `reversal_transaction_id` na original e não toca no `status`. O desfazer só pega a original marcada por aquele estorno; por outro estorno, é silencioso.

## Instrução

Escrever, em vermelho, os testes das recusas, da marca e do desfazer, com o kit da TASK-044. A original e o estorno são montados pela `spx_log_transaction`, da TASK-049. Cada teste confere o log antes e depois da chamada.

- Cenário 14: cada recusa confere `type`, `code` e `source` de `p_error`.
- Borda `E7`: o desfazer por um estorno que não marcou a original devolve `p_rows = 0` e `p_error` nulo, e a original continua com a marca do estorno que a fez.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Sql/ReversalRoutineTests.cs` — criar

## Critério de aceite

Ter um teste por linha da tabela do cenário 14, o da marca e do desfazer e o da borda `E7`, todos falhando porque a rotina não existe.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes escritos como teste, em vermelho: Cenário 14; borda `E7`
- [x] Os testes que já existiam seguem verdes; os novos falham por falta da rotina até a TASK-051
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 231 · falhou: 7 · concluído com êxito: 224 · ignorados: 0
```

Os 7 que falham são os desta TASK, todos com `42883`: `bks.spx_reverse_transaction` não existe. Cada
recusa e a borda `E7` comparam o `business_log` inteiro antes e depois da chamada.

## A forma de chamada que os testes fixam

A `bks.spx_reverse_transaction` recebe `p_tenant_id`, `p_original_transaction_id`,
`p_reversal_transaction_id` e `p_undo`, este com padrão `false`. Devolve `p_rows` e `p_error`, os dois
`INOUT` com padrão nulo. Nas montagens, a marca já feita da recusa `60603` vem de um `Cancel` sobre a linha
`C`, e a da `60604`, de um `UPDATE` direto, para não depender da própria rotina.
