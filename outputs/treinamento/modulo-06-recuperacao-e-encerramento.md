# Módulo 6 — Recuperação de estado e encerramento da execução desconhecida

**Objetivo:** apurar o estado de uma transação pelo NSU (número sequencial único) ou pela chave, ler as
ações permitidas e encerrar a chave presa de uma execução que perdeu o desfecho.

**Duração estimada:** 55 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 12 |
| Demonstração | 8 |
| Exercícios | 35 |

**Pré-requisito:** módulo 5.

## Conceito

**A recuperação só lê.** `RecoverAsync` apura o estado pelo NSU e pelo código.
`RecoverByKeyAsync` apura pelo código e pela chave. Nenhuma das duas chama a `spt` nem grava nada.

No exemplo, as rotas são `GET /wallet/payments/{id}` e `GET /wallet/payments/by-key`, esta com a chave no
cabeçalho `Idempotency-Key`. A resposta traz `status`, `allowed_actions`, `created_at`, `completed_at` e, no
estorno, `reversal_transaction_id` e `reversal_of`.

Com linha no log, o estado sai do log e da trilha da chave. Sem linha no log, sai da chave e da idade dela,
medida pelo relógio do banco contra o `timeout_seconds` do catálogo:

| `status` | Quando | `allowed_actions` |
|---|---|---|
| `Executing` | a chave está em andamento, dentro do tempo limite | nenhuma |
| `ExecutionUnknown` | a chave está em andamento além do tempo limite, sem linha no log | `Close` |
| `Executed` | o `Execute` gravou e a decisão não veio | `Confirm` e `Cancel` |
| `Confirmed` | a transação foi confirmada | `Reverse` |
| `Reversed` | a confirmada foi estornada ou desfeita | nenhuma |
| `Cancelled` | a transação foi cancelada, ou a chave falhou antes de gravar | nenhuma |
| `CompensationFailed` | o `Cancel` da compensação falhou | nenhuma |

A transação que não existe, a de outro código e a de outro tenant recusam com o mesmo `60706`, sem dizer
qual dos três casos houve.

**O encerramento resolve a execução desconhecida.** Quando a aplicação cai durante a chamada, a chave
pode ficar em andamento para sempre. O reenvio dela recebe `40010`, e ninguém sabe se a `spt` gravou.

`CloseUnknownAsync` conclui essa chave em erro, com a causa `60708`. Só passa quando o estado é
`ExecutionUnknown`; qualquer outro recusa com `60707`, que nomeia o estado. Só o mesmo usuário e o mesmo
dispositivo que abriram a chave conseguem encerrar; outro recusa com `60700`.

Depois do encerramento, uma `spt` atrasada não grava: a etapa 1 do registro recusa com `60708` quando a
chave já está concluída. O fluxo típico é de um worker do host, que varre as chaves órfãs e encerra as
desconhecidas.

## Demonstração

Rode, no `.http` da API, o bloco "Estorno" até a "Recuperação de NSU que não existe". A pendente aparece
`Executed`, com `Confirm` e `Cancel`, pelo NSU e pela chave. O NSU 999999999 volta `422` com `60706`.

```http
GET {{api}}/wallet/payments/by-key
X-User-Id: u-1
X-Device-Id: dev-1
Idempotency-Key: pag-003
```

Abra o `TransactionStateView` e mostre que a API não expõe o cabeçalho nem o que o log gravou: só o estado
e as ações.

## Exercícios

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-Device-Id: dev-1`. Use `X-User-Id: u-1`, salvo quando o exercício pede outro.
Os pagamentos usam a conta `acc-t05`, do módulo 5.

**Exercício 1 — a pendente.** Reserve 50,00 com a chave `m06-{{s}}-r1` e `# @name r1`. Recupere pelo NSU e
pela chave. Anote `status` e `allowed_actions` das duas respostas.

**Exercício 2 — depois de confirmar.** Confirme o `r1` e recupere pelo NSU. Anote `status`,
`allowed_actions` e se `completed_at` veio preenchido.

**Exercício 3 — o que não existe.** Recupere pela chave `m06-{{s}}-nunca`, que nunca foi usada. Depois
recupere pela chave de uma recusa da validação: mande um pagamento de valor zero com a chave
`m06-{{s}}-zero` e recupere por ela. Anote os dois códigos.

**Exercício 4 — encerrar o que tem desfecho.** Chame `POST /wallet/payments/close` com a chave
`m06-{{s}}-r1`. Depois chame a mesma rota sem o cabeçalho `Idempotency-Key`. Anote os códigos.

**Exercício 5 — a chave presa.** Simule uma aplicação que caiu depois de abrir a chave. No `psql`, abra a
chave pela rotina do motor, como o motor faria:

```sql
CALL bks.spx_idempotency(
    p_tenant_id => 'demo', p_channel => 'wallet', p_idempotency_key => 'm06-a1-orfa',
    p_transaction_code => 'WALLET.PAYMENT', p_action => 2::smallint, p_status => 1::smallint,
    p_user_id => 'u-1', p_device_id => 'dev-1', p_rows => NULL);
```

Recupere pela chave `m06-{{s}}-orfa` e anote o estado. Mande `POST /wallet/payments` com
`{ "account_id": "acc-t05", "amount": 10.00 }` e essa chave. Anote a resposta.

**Exercício 6 — o tempo limite.** Envelheça a chave além dos 30 segundos do catálogo:

```sql
UPDATE bks.idempotency SET created_at = now() - interval '5 minutes'
 WHERE tenant_id = 'demo' AND channel = 'wallet' AND idempotency_key = 'm06-a1-orfa';
```

Recupere pela chave de novo e anote o estado e as ações.

**Exercício 7 — o encerramento.** Chame `POST /wallet/payments/close` com a chave `m06-{{s}}-orfa`, primeiro
com `X-User-Id: u-2`, depois com `u-1`. Anote as duas respostas. Por fim, reenvie o pagamento do exercício
5 com a mesma chave.

## Gabarito

**Exercício 1.** As duas voltam `200` com `status` igual a `Executed` e `allowed_actions` igual a
`["Confirm", "Cancel"]`. Os dois caminhos acham a mesma linha do log.

**Exercício 2.** `200` com `status` igual a `Confirmed`, `allowed_actions` igual a `["Reverse"]` e
`completed_at` preenchido.

**Exercício 3.** As duas voltam `422` com `60706`. A chave que nunca existiu não tem o que apurar. A chave da
recusa da validação também não existe: a validação recusa antes da guarda da chave.

**Exercício 4.** O primeiro volta `422` com `60707`, tipo `Business`: a chave tem linha no log e está
`Confirmed`. O segundo volta `422` com `40007`, tipo `Contract`, e `60999`.

**Exercício 5.** A recuperação volta `200` com `status` igual a `Executing` e `allowed_actions` vazio. O
pagamento volta `422` com `40010`, tipo `Contract`, e `60999`: a chave está em andamento.

**Exercício 6.** `200` com `status` igual a `ExecutionUnknown` e `allowed_actions` igual a `["Close"]`. A
chave está em andamento há mais tempo que o limite do código, e não há linha no log.

**Exercício 7.** Com `u-2`, `422` com `60700`, que nomeia o `UserId`. Com `u-1`, `200` com `status` igual a
`Cancelled`. O reenvio do pagamento volta `422` com `60708`, tipo `Business`, sozinho: a chave encerrada
guarda essa causa, e o reenvio a devolve.
