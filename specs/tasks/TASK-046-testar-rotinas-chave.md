---
relacionada: [ADR-049, ADR-052]
---
# Task — TASK-046: Testar as rotinas da chave de idempotência

**Feature:** marco `F1` — esquema SQL
**Test Spec:** `specs/tests/TEST-esquema-sql.md`
**Projeto:** bks-motor-sdk
**Tipo:** Teste
**Padrão:** [ALT-4] UtilityScript
**Método semântico alvo:** n/a
**Agente:** implementador
**Dependências:** TASK-045
**Status:** Concluída em 2026-11-17, na tentativa 2 do LOOP-4

---

## Contexto

A `bks.fcn_idempotency` traduz o estado da chave no `outcome` e só lê (regra 12 da FEAT (especificação de feature) do esquema). A `bks.spx_idempotency` grava o estado, acrescenta uma linha de trilha por chamada e roda na transação de quem chama (regra 13). Gravar estado numa chave concluída, ou 2 e 3 numa chave ausente, é erro de programação e lança `22023`. A chave é `(tenant_id, channel, idempotency_key)`, e dois tenants com a mesma chave coexistem (regra 10).

## Instrução

Escrever, em vermelho, os testes da consulta e da gravação da chave, com o kit da TASK-044 e os parâmetros ligados por nome. A chave do cenário é `acme`, `wallet`, `k-1`; cada teste usa base própria ou tenant próprio. Os estados de partida do cenário 8 são montados por `spx_idempotency`, salvo a chave ausente. Os dois casos de `22023` do cenário 9 conferem também que a chave e a trilha ficaram como estavam.

## Arquivos a criar ou modificar

- `app/dotnet/tests/Bks.Engine.Tests/Sql/IdempotencyRoutineTests.cs` — criar

## Critério de aceite

Ter um teste por linha da tabela do cenário 8, os três do cenário 9 e o da borda `E8`, todos falhando porque as rotinas não existem.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-esquema-sql.md` correspondentes escritos como teste, em vermelho: Cenários 8 e 9; borda `E8`
- [x] Os testes que já existiam seguem verdes; os novos falham por falta das rotinas até a TASK-047
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo

## Verificação

```
dotnet build Bks.Engine.slnx → 0 Aviso(s) · 0 Erro(s)
dotnet test Bks.Engine.slnx  → total: 208 · falhou: 9 · concluído com êxito: 199 · ignorados: 0
```

Os 9 que falham são os desta TASK: cinco linhas do cenário 8, três do cenário 9 e a borda `E8`. Todos
caem em `42883`, `bks.fcn_idempotency` ou `bks.spx_idempotency` inexistente. A tentativa 1 parou no
analisador `xUnit1051`; o registro está em `sessions/2026-11-17-loop.md`.
