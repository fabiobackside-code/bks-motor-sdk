# Módulo 8 — Pós-processamento e compensação

**Objetivo:** escolher entre pós-processamento crítico e não crítico, ver o motor desfazer sozinho a
transação cujo crítico falhou e provocar uma compensação depois do `Execute`.

**Duração estimada:** 60 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 15 |
| Demonstração | 8 |
| Exercícios | 37 |

**Pré-requisito:** módulos 1 a 7.

## Conceito

**O pós-processamento roda depois do executor.** Ele deriva de `BksPostProcessingStep<TEnvelope, TOut>` e
implementa `ProcessAsync`, que recebe o envelope e o resultado do executor, sucesso ou falha. Roda sempre
que o executor foi chamado. Não roda quando a chamada parou antes: recusa de contrato, de validação ou da
chave, e reenvio.

**A criticidade não tem padrão.** O registro exige `critical: true` ou `critical: false`. Só o consumidor
sabe se a notificação, o recibo ou a integração pode faltar.

- **O não crítico** não segura a resposta. Roda em segundo plano, num escopo de injeção de dependência
  próprio, e a falha dele fica só no span. O motor não garante que ele termine se o processo parar.
- **O crítico** roda antes da resposta. Com o executor em sucesso, a falha do crítico desfaz a transação.

No exemplo, o `WALLET.PAYMENT` registra `.PostProcessing<PaymentNotification>(critical: false)`, que escreve
no log da API. O `WALLET.PAYMENT.RECEIPT` registra `.PostProcessing<PaymentReceipt>(critical: true)`, que
recusa com `62107` quando a entrada traz `"fail_receipt": true`.

**O desfazer do crítico é um estorno automático.** O motor chama o `Cancel` da `spt` sobre a mesma
transação, com `p_expected_status` igual a `Confirmed`. A `spt` desfaz o débito e a reserva. A resposta é o
erro do pós seguido de `50205`, tipo `Infrastructure`. A chave, que estava concluída com sucesso, passa a
erro, e o reenvio devolve os mesmos dois erros.

A transação desfeita fica com status `C` e a marca `reversed_at`, sem `reversal_transaction_id`. É assim
que o log distingue o desfazer da própria transação do estorno feito por outra.

**A compensação desfaz o que o `Execute` já commitou.** A base do executor chama o `CancelAsync` sozinha
quando algo falha depois do commit do `Execute`. O executor do consumidor não escreve `try` nem `catch`
para isso. Disparam a compensação:

- a falha que o `ExecuteAsync` devolve depois de chamar a `spt`;
- a saída do `Execute` fora do `output_schema` do catálogo;
- a recusa da `spt` no `Confirm`.

A falha da própria `spt` no `Execute` não compensa, porque o `ROLLBACK` dela já desfez tudo. A resposta da
compensação continua sendo a falha que a motivou.

## Demonstração

Rode, no `.http` da API, o bloco do pagamento com recibo: o que falha, a recuperação, o reenvio e o que
sai.

```http
POST {{api}}/wallet/receipt-payments
Content-Type: application/json
X-User-Id: u-1
X-Device-Id: dev-1
Idempotency-Key: rec-001

{ "account_id": "acc-001", "amount": 40.00, "fail_receipt": true }
```

A resposta é `422` com `62107` e `50205`. Abra o `PaymentReceipt` e mostre que ele não desfaz nada: só
devolve a falha. Quem desfaz é o motor.

## Exercícios

Crie a conta do módulo:

```sql
INSERT INTO wallet.account (tenant_id, account_id, password_hash, balance)
VALUES ('demo', 'acc-t08', crypt('treino', gen_salt('bf')), 1000.00)
ON CONFLICT ON CONSTRAINT pk_account DO UPDATE SET balance = 1000.00, reserved = 0;
```

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-User-Id: u-1` e `X-Device-Id: dev-1`. Deixe o console da API à vista.

**Exercício 1 — o não crítico.** Reserve 10,00 da `acc-t08` em `POST /wallet/payments`, com a chave
`m08-{{s}}-n1`. Procure no console da API a linha da notificação e anote o NSU (número sequencial único) e
o desfecho. Cancele a reserva em seguida, com a mesma chave.

**Exercício 2 — quando o pós não roda.** Mande um pagamento de valor zero com a chave `m08-{{s}}-n2`.
Procure no console uma notificação nova.

**Exercício 3 — o crítico que falha.** Pague com recibo `{ "account_id": "acc-t08", "amount": 80.00, "fail_receipt": true }`,
com a chave `m08-{{s}}-r1`. Anote a resposta. Leia o saldo da conta e rode:

```sql
SELECT b.status, b.reversed_at IS NOT NULL AS marked, b.reversal_transaction_id, i.status AS key_status,
       (SELECT count(*) FROM wallet.payment AS p WHERE p.tenant_id = b.tenant_id AND p.transaction_id = b.transaction_id) AS payment_rows
  FROM bks.business_log AS b
  JOIN bks.idempotency AS i ON i.tenant_id = b.tenant_id AND i.channel = b.channel AND i.idempotency_key = b.idempotency_key
 WHERE b.tenant_id = 'demo' AND b.idempotency_key = 'm08-a1-r1';
```

**Exercício 4 — a recuperação e o reenvio.** Recupere a chave `m08-{{s}}-r1` em
`GET /wallet/receipt-payments/by-key`. Anote `status`, `reversal_of` e `reversal_transaction_id`. Reenvie o
pagamento com a mesma chave e o mesmo corpo. Anote a resposta e o saldo.

**Exercício 5 — o crítico que passa.** Pague com recibo 80,00 da `acc-t08`, sem `fail_receipt`, com a chave
`m08-{{s}}-r2`. Anote o status e o saldo.

**Exercício 6 — a compensação.** Faça a saída do `Execute` do aluno violar o catálogo. Exija um campo que a
`spt` não devolve:

```sql
UPDATE bks.transaction_catalog
   SET output_schema = jsonb_set(output_schema, '{required}', '["transaction_id", "student_number"]')
 WHERE transaction_code = 'GYM.STUDENT.CREATE' AND active;
```

Cadastre `{ "name": "Eva Torres", "birth_date": "1992-03-03" }` em `POST /gym/students`, com a chave
`m08-{{s}}-c1`. Anote a resposta. Rode:

```sql
SELECT b.status, b.reversed_at IS NOT NULL AS marked, i.status AS key_status,
       (SELECT count(*) FROM gym.student AS s WHERE s.tenant_id = b.tenant_id AND s.transaction_id = b.transaction_id) AS student_rows
  FROM bks.business_log AS b
  JOIN bks.idempotency AS i ON i.tenant_id = b.tenant_id AND i.channel = b.channel AND i.idempotency_key = b.idempotency_key
 WHERE b.tenant_id = 'demo' AND b.idempotency_key = 'm08-a1-c1';
```

Ao fim, volte o catálogo:

```sql
UPDATE bks.transaction_catalog
   SET output_schema = jsonb_set(output_schema, '{required}', '["transaction_id"]')
 WHERE transaction_code = 'GYM.STUDENT.CREATE' AND active;
```

## Gabarito

**Exercício 1.** A reserva volta `200`. O console mostra `Notificação do pagamento <NSU>: sucesso True`, com
o mesmo NSU da resposta. A linha não traz a conta nem o valor. O cancelamento também dispara o pós, e uma
segunda linha aparece.

**Exercício 2.** `422` com `62106`, e nenhuma notificação nova. A validação recusou antes do executor, e o
pós só roda quando o executor foi chamado.

**Exercício 3.** `422` com `62107`, tipo `Business`, seguido de `50205`, tipo `Infrastructure`. O saldo
continua 1000,00. A consulta devolve `status` igual a `C`, `marked` verdadeiro, `reversal_transaction_id`
nulo, `key_status` igual a `3` e `payment_rows` igual a `0`.

**Exercício 4.** A recuperação volta `200` com `status` igual a `Reversed` e os dois campos de estorno
nulos: a desfeita não é um estorno, é o mesmo NSU voltado atrás. O reenvio volta `422` com os mesmos
`62107` e `50205`, e o saldo continua 1000,00.

**Exercício 5.** `200`, e o saldo cai para 920,00 de uma vez: o `Execute` reservou, o `Confirm` debitou e o
recibo passou.

**Exercício 6.** `422` com `50107`, tipo `Infrastructure`, e `60999`. A consulta devolve `status` igual a
`P`, `marked` verdadeiro, `key_status` igual a `3` e `student_rows` igual a `0`. O `Execute` commitou o
aluno, a saída violou o `output_schema`, e a base chamou o `Cancel`, que apagou o aluno e marcou o log.
