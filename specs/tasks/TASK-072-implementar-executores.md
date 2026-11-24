---
relacionada: [ADR-006, ADR-039, ADR-040, ADR-053, ADR-054]
---
# Task — TASK-072: Implementar a [20] e o executor

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — a `[20]` e o executor
**Agente:** implementador
**Dependências:** TASK-071
**Status:** Concluída em 2026-11-23, na primeira tentativa do LOOP-4: `0 Aviso(s) · 0 Erro(s)`,
`total: 387 · falhou: 2 · ignorados: 0`. Os dois que falham são o segundo bloco do cenário 58, que espera
a compensação da TASK-078. A porta da chave ganhou `FailAsync`, a conclusão em 3 da regra 32. A origem
`source` declarada pela `spt` não chega ao `BksError`, cuja `Source` é calculada no construtor.

---

## Contexto

Os testes da TASK-071 estão vermelhos. Entram a `[20]`, a condução da base única, os guardas da chamada e
a montagem da máscara e do `p_context` num ponto só. As regras são as 24 a 36, 45, 46, 50, 51 e 79 da
FEAT (especificação de feature). O `Cancel` pela base entra na TASK-078.

## Instrução

- **`[20]`:** só no código com `uses_idempotency`. Consulta pela porta da chave; desfecho diferente de 0
  recusa com `40008`; desfecho 0 pede o estado 1, e `p_rows = 0` recusa com `40008`, antes do `Validate`.
  Sem idempotência, a porta da chave não é chamada.
- **Base:** `ValidateAsync` com máscara 1; `ApplyRuleAsync`, salvo no código com `rule_in_spt`;
  `ExecuteAsync`; `ConfirmAsync` com o `transaction_id` do `Execute`. A mesma condução vale para gravação
  e para consulta.
- **Falha antes do commit do `Execute`:** no código com idempotência, grava a chave em 3 com o primeiro
  erro. A saída é a do `Confirm`; vazia, a do `Execute`. O resultado leva o `TransactionId` só no código
  com `writes_log`.
- **Guardas:** segunda chamada devolve `50202` e falha a ação; ação transicionadora que devolve sucesso
  sem chamar a `spt` vira `50201`, em toda transação. `ValidateAsync` fica livre.
- **Ponto único em `Internal/Domain/`:** monta a máscara, com o bit 16 pelo `writes_log` e nunca no
  `Validate`, e os estados da regra 51. Monta também o `p_context`, `{"bks": {"rule_in_spt": <valor da
  coluna>}}`, igual em toda chamada da transação. Duas transicionadoras recusam com `40006`. O
  `p_transaction_id` vai `0` no `Execute`; no `Confirm` e no `Cancel`, o que o `Execute` devolveu.
- **Uso concorrente:** a marca da TASK-066 recusa com `40009` e é solta em qualquer saída.

O executor e o envelope são resolvidos do escopo da sessão, em `Internal/Session/`. O núcleo só vê o
contexto, a linha do catálogo e o resultado de cada chamada.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Internal/Pipeline/` — modificar: a `[20]`, a `[40]` e os guardas
- `app/dotnet/src/Bks.Engine/Internal/Domain/` — criar: a máscara, o `p_context` e o estado por ação
- `app/dotnet/src/Bks.Engine/Sessions/Transactions/` — modificar: os membros `internal` que o núcleo chama
- `app/dotnet/README.md` — modificar: um executor que grava só com `ApplyRuleAsync`, uma consulta cujo
  `ApplyRuleAsync` só devolve a validação, e as três colunas do catálogo
- `app/dotnet/ARCHITECTURE.md` — modificar: a base única, a chave antes do `Execute`, a máscara e o
  `p_context` pelo catálogo

## Critério de aceite

Os testes da TASK-071 passam, salvo o segundo bloco do cenário 58, que espera a compensação da TASK-078.
A suíte inteira segue verde nos demais, com `ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes passando: 7, 15, 26, 28, 34, 35, 42, 59,
      60, 61 e o primeiro bloco do 58; bordas `E5` e `E6`
- [x] Estado de cada fase verificado no valor que ela devolve; o contexto sai como entrou
- [x] Sem regressões nos testes existentes
- [x] `PublicApi/Bks.Engine.publicapi.txt` segue batendo: nada público novo
- [x] README.md e ARCHITECTURE.md atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] `writing_guard` sem achado no `README.md` e no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
