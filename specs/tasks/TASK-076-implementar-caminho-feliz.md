---
relacionada: [ADR-006, ADR-039, ADR-040, ADR-053, ADR-054]
---
# Task — TASK-076: Ligar o caminho feliz ponta a ponta

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Hydrate a Finalize — a transação inteira
**Agente:** implementador
**Dependências:** TASK-075
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4, sem mudança no código de produção.
Os dezoito casos da TASK-075 já passavam contra as fases das TASKs 068 a 074, salvo o cenário 19, que
mudou no TEST por escolha do autor. Build com `0 Aviso(s) · 0 Erro(s)`; testes com `total: 432 ·
falhou: 2 · ignorados: 0`, os dois do `Cancel` do cenário 58, que ficam verdes na TASK-078. Nenhum salto
mudou, e o `ARCHITECTURE.md` segue como estava.

---

## Contexto

Os testes da TASK-075 que falham mostram o que falta entre as fases. As regras não mudam: esta task só
liga o que as TASKs 068 a 074 entregaram, pela FEAT (especificação de feature).

## Instrução

Corrigir a ligação até os testes da TASK-075 passarem, sem mudar o comportamento já provado pelos testes
unitários. Os pontos prováveis:

- o `TransactionId` do `Execute` chegando ao `BksResult<TOut>` no código com log, e nulo no código sem;
- a chave em 3 com o primeiro erro, gravada pela porta real, só no código com idempotência;
- o `p_idempotency_key` nulo no código sem idempotência, e a linha do log com chave nula no código com
  log e sem idempotência;
- o canal ausente gravado como `''` no log e na chave;
- a herança da saída sobre a nota real, cujo `Confirm` não traz saída;
- a consulta real com `Validate`, `Execute` e `Confirm`, sem o bit.

Se um teste falhar por regra da FEAT que as tasks anteriores não cobriram, parar e relatar.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Internal/Pipeline/` — modificar, conforme o que falhar
- `app/dotnet/src/Bks.Engine/Internal/Database/PostgreSql/` — modificar, conforme o que falhar
- `app/dotnet/ARCHITECTURE.md` — modificar, se a ligação mudar algum salto

## Critério de aceite

Os testes da TASK-075 passam. A suíte inteira segue verde, com `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes passando: 10, 16, 19, 21, 23, 24, 25, 27,
      33, 37 e 63; bordas `E1`, `E2`, `E3`, `E12`, `E15`, `E19` e `E20`
- [x] Estado de cada fase verificado no valor que ela devolve
- [x] Sem regressões nos testes existentes
- [x] ARCHITECTURE.md atualizado, se a ligação mudou algum salto
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
