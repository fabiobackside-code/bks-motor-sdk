---
relacionada: [ADR-005, ADR-039, ADR-052, ADR-053, ADR-054]
---
# Task — TASK-078: Implementar a compensação e o desfecho incerto

**Feature:** marco `F1` — executor, caminho feliz e compensação (4a)
**Test Spec:** `specs/tests/TEST-transacao-executor.md`
**Projeto:** bks-motor-sdk
**Tipo:** Implementação
**Padrão:** `[TXC]`, o contexto da transação
**Método semântico alvo:** Apply — `CancelAsync`
**Agente:** implementador
**Dependências:** TASK-077
**Status:** Concluída em 2026-11-24, na primeira tentativa do LOOP-4. Build com `0 Aviso(s) · 0 Erro(s)`;
testes com `total: 444 · falhou: 0 · ignorados: 0`. A compensação mora no `ActionGateway.CompensateAsync`,
e a base passa por ele toda falha da condução; a saída da `spt` é conferida contra o `output_schema` pelo
`MessageContract.CheckOutput`. Duas mudanças fora do previsto:
- a corrida do cenário 55 e da `E4` vinha da `spx_idempotency`, que fazia `INSERT` sem `ON CONFLICT` e
  devolvia `23505`. A rotina agora devolve `p_rows = 0`, como a regra 26 manda;
- o par reportável que o núcleo acrescenta perdia o `TransactionId`; agora o preserva, o que fecha o
  cenário 56.

A causa do `Cancel` no cancelamento da chamada é o `Business` padrão das options, porque a FEAT não tem
código para isso. A exceção do consumidor depois do `Execute` não compensa: a FEAT só a trata antes do
`Execute`, no cenário 35.

---

## Contexto

Os testes da TASK-077 estão vermelhos, e o segundo bloco do cenário 58 também. Entra a compensação pela
base, pelas regras 20, 37 a 44 e 79 da FEAT (especificação de feature). O `CancelAsync` e o
`ToCancelMessage` já existem na forma pública, da TASK-063; aqui a base passa a chamá-los.

## Instrução

- A base chama `CancelAsync` quando falha, depois do `Execute` bem-sucedido, em toda transação: a ação
  `ExecuteAsync` depois da `spt`, a saída do `Execute` fora do `output_schema`, a recusa da `spt` do
  `Confirm` ou a ação `ConfirmAsync`. A `cause` é o primeiro erro da falha.
- O `Cancel` vai com máscara 24 no código com log e 8 no código sem, o `transaction_id` do `Execute`,
  `Executed` esperado e `Cancelled` como alvo, e a mensagem de `ToCancelMessage(cause)`. A máscara sai do
  mesmo ponto único da TASK-072.
- A resposta é a falha que motivou o `Cancel`, com o `TransactionId` quando houver e o par reportável
  quando não traz `Business`. O `Cancel` que falha acrescenta `Infrastructure` `50204`.
- Tempo esgotado no `Execute` ou no `Confirm` não compensa: `50104`, com o `TransactionId` quando houver.
- A saída do `Confirm` fora do `output_schema` devolve `50107` com o `TransactionId`, sem `Cancel`.
- Cancelamento da chamada entre o `Execute` e o `Confirm`: a base chama `CancelAsync` com um token que não
  está cancelado e depois deixa a `OperationCanceledException` seguir.

## Arquivos a criar ou modificar

- `app/dotnet/src/Bks.Engine/Internal/Pipeline/` — modificar: a compensação
- `app/dotnet/src/Bks.Engine/Internal/Contract/` — modificar: a conferência do `output_schema`
- `app/dotnet/README.md` — modificar: a compensação feita pela base, em toda transação, sem `try` nem
  `catch` do consumidor
- `app/dotnet/ARCHITECTURE.md` — modificar: quando a base compensa, quando não, e por quê

## Critério de aceite

Os testes da TASK-077 e o segundo bloco do cenário 58 passam. A suíte inteira segue verde, com
`ignorados: 0`.

## Definição de pronto

- [x] Código criado/modificado conforme instrução
- [x] Critério de aceite verificado (manualmente ou por teste)
- [x] Cenários do `TEST-transacao-executor.md` correspondentes passando: 22, 29, 30, 31, 32, 55, 56, 62 e
      o segundo bloco do 58; bordas `E4`, `E7` e `E9`
- [x] Estado de cada fase verificado no valor que ela devolve
- [x] Sem regressões nos testes existentes
- [x] README.md e ARCHITECTURE.md atualizados com o que esta task produziu
- [x] Comentários seguem a convenção: contrato e guarda no código; decisão no `ARCHITECTURE.md`
- [x] `writing_guard` sem achado no `README.md` e no `ARCHITECTURE.md`
- [x] Task marcada como Concluída neste arquivo
