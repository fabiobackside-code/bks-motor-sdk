# Módulo 5 — Execução pendente e decisão posterior

**Objetivo:** executar um pagamento que fica pendente, decidir depois entre confirmar e cancelar, e prever
a recusa de cada decisão fora de hora.

**Duração estimada:** 60 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 12 |
| Demonstração | 8 |
| Exercícios | 40 |

**Pré-requisito:** módulos 1 a 4.

## Conceito

**A execução pendente para antes do `Confirm`.** O `ExecutePendingAsync` valida, aplica a regra e executa.
O sucesso traz a saída do `Execute` e o NSU (número sequencial único) em `transaction_id`. A linha do log
fica `P`, e a chave fica em `4`, aguardando decisão.

O código precisa de `writes_log`; sem ele, o modo pendente recusa com `40011`. Sem log, não haveria o que
decidir depois.

No exemplo, a `wallet.spt_payment` divide o pagamento em três passos:

- o `Execute` reserva o valor: soma em `reserved` e grava `wallet.payment` com status `R`;
- o `Confirm` debita a reserva: tira de `balance` e de `reserved` e passa o pagamento a `D`;
- o `Cancel` libera a reserva e apaga o pagamento.

**A decisão vem depois, por outra requisição.** As rotas `POST /wallet/payments/{id}/confirm` e
`POST /wallet/payments/{id}/cancel` recebem o NSU na rota e chamam `ConfirmPendingAsync` e
`CancelPendingAsync`.

**A decisão precisa do mesmo cabeçalho da execução.** O motor compara o usuário, o dispositivo, o canal, a
chave e o aprovador com o que o log gravou. A primeira diferença recusa com `60700`, e a mensagem nomeia o
campo, sem os valores.

**A decisão tem uma tabela de aceitação:**

| Situação | Resposta |
|---|---|
| pendente | confirma, ou cancela |
| a mesma decisão repetida | o desfecho da primeira vez, sem chamar a `spt` |
| confirmar a cancelada | `60702` |
| cancelar a confirmada | `60701` |
| NSU sem pendente nesse código | `60701` |

**O envelope é remontado do log.** O registro usa `Envelope(create, rehydrate)`. Na decisão, o
`PaymentEnvelope.Rehydrate` lê a `PaymentOrder` que o `Execute` gravou como entrada. O pedido original do
cliente não volta na decisão.

A falha da decisão não compensa: a transação segue pendente e pode ser decidida de novo.

## Demonstração

Rode, no `.http` da API, o bloco "Pagamento pendente", da reserva de `pag-001` ao cancelamento de
`pag-002`. A confirmação com `X-User-Id: u-2` volta `422` com `60700`, e a com `u-1` volta `200`.

```http
POST {{api}}/wallet/payments/{{pagamento.response.body.$.transaction_id}}/confirm
X-User-Id: u-1
X-Device-Id: dev-1
Idempotency-Key: pag-001
```

Abra o `TransactionEndpoints.MapDecision` e mostre que a rota não lê corpo: o NSU vem da rota, e a chave,
do cabeçalho.

## Exercícios

Crie a conta do módulo no `psql`. A instrução volta a conta a 1000,00 se você repetir o módulo:

```sql
INSERT INTO wallet.account (tenant_id, account_id, password_hash, balance)
VALUES ('demo', 'acc-t05', crypt('treino', gen_salt('bf')), 1000.00)
ON CONFLICT ON CONSTRAINT pk_account DO UPDATE SET balance = 1000.00, reserved = 0;
```

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-Device-Id: dev-1`. Use `X-User-Id: u-1`, salvo quando o exercício pede outro.
Para ler a conta, use:

```sql
SELECT balance, reserved FROM wallet.account WHERE tenant_id = 'demo' AND account_id = 'acc-t05';
```

**Exercício 1 — a reserva.** Mande `POST /wallet/payments` com `{ "account_id": "acc-t05", "amount": 300.00 }`
e a chave `m05-{{s}}-p1`, com `# @name p1` acima da requisição. Anote o `transaction_id`. Leia a conta, a
linha do log e a chave:

```sql
SELECT b.status AS log_status, i.status AS key_status
  FROM bks.business_log AS b
  JOIN bks.idempotency AS i ON i.tenant_id = b.tenant_id AND i.channel = b.channel AND i.idempotency_key = b.idempotency_key
 WHERE b.tenant_id = 'demo' AND b.idempotency_key = 'm05-a1-p1';
```

**Exercício 2 — o reenvio da pendente.** Reenvie a mesma chave com o mesmo corpo. Anote o `transaction_id` e
leia a conta de novo.

**Exercício 3 — o cabeçalho errado.** Confirme o pagamento do exercício 1 duas vezes, e as duas devem
falhar: uma com `X-User-Id: u-2` e a chave certa, outra com `u-1` e sem o cabeçalho `Idempotency-Key`.
Anote o código de cada uma.

```http
POST {{api}}/wallet/payments/{{p1.response.body.$.transaction_id}}/confirm
X-User-Id: u-2
X-Device-Id: dev-1
Idempotency-Key: m05-{{s}}-p1
```

**Exercício 4 — a confirmação.** Confirme com `u-1` e a chave certa. Anote o status e o corpo. Leia a conta
e a consulta do exercício 1. Confirme de novo e leia a conta mais uma vez.

**Exercício 5 — o cancelamento.** Reserve 200,00 com a chave `m05-{{s}}-p2` e `# @name p2`. Cancele com a
chave certa. Anote o status e o corpo. Leia a conta e rode:

```sql
SELECT b.status, b.reversed_at IS NOT NULL AS marked, i.status AS key_status,
       (SELECT count(*) FROM wallet.payment AS p WHERE p.tenant_id = b.tenant_id AND p.transaction_id = b.transaction_id) AS payment_rows
  FROM bks.business_log AS b
  JOIN bks.idempotency AS i ON i.tenant_id = b.tenant_id AND i.channel = b.channel AND i.idempotency_key = b.idempotency_key
 WHERE b.tenant_id = 'demo' AND b.idempotency_key = 'm05-a1-p2';
```

**Exercício 6 — a decisão fora de hora.** Confirme o pagamento `p2`, já cancelado. Depois cancele o `p1`, já
confirmado. Use a chave de cada um. Anote os dois códigos.

**Exercício 7 — o saldo livre.** Com a conta em 700,00, reserve 500,00 com a chave `m05-{{s}}-p3`. Em
seguida reserve 300,00 com a chave `m05-{{s}}-p4`. Anote as duas respostas e explique a segunda pelo
`reserved`.

## Gabarito

**Exercício 1.** `200` com `transaction_id`, `account_id` igual a `acc-t05` e `amount` igual a 300. A
conta fica com `balance` 1000,00 e `reserved` 300,00. A consulta devolve `log_status` igual a `P` e
`key_status` igual a `4`.

**Exercício 2.** `200` com o mesmo `transaction_id`. A conta continua com `reserved` 300,00: o reenvio da
chave aguardando decisão devolve a saída do `Execute`, sem reservar de novo.

**Exercício 3.** As duas voltam `422` com `60700`, tipo `Business`. A primeira difere no `UserId`, e a
segunda, no `IdempotencyKey`. Nada muda na conta.

**Exercício 4.** `200` com o mesmo corpo da reserva: o `Confirm` da `spt` não devolve saída, e vale a do
`Execute`. A conta fica com `balance` 700,00 e `reserved` 0,00. A consulta devolve `log_status` igual a
`C` e `key_status` igual a `2`. A segunda confirmação volta `200` com o mesmo corpo, e a conta não muda.

**Exercício 5.** `200` sem corpo: o cancelamento pedido é sucesso e não tem saída. A conta volta a
`reserved` 0,00, com `balance` 700,00. A consulta devolve `status` igual a `P`, `marked` verdadeiro,
`key_status` igual a `3` e `payment_rows` igual a `0`. A cancelada guarda o status que tinha e ganha a marca
`reversed_at`.

**Exercício 6.** Confirmar a cancelada volta `422` com `60702`. Cancelar a confirmada volta `422` com
`60701`. Nenhuma das duas chama a `spt`.

**Exercício 7.** A primeira volta `200` e deixa `reserved` em 500,00. A segunda volta `422` com `62104`: o
saldo livre é `balance` menos `reserved`, 200,00, menor que 300,00. Para limpar, cancele o `p3` com a chave
dele.
