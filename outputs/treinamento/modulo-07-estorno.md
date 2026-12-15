# Módulo 7 — Estorno de uma transação confirmada

**Objetivo:** registrar um código de estorno, estornar um pagamento confirmado e prever as recusas do
estorno fora de hora, conferindo a marca no log.

**Duração estimada:** 50 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 10 |
| Demonstração | 8 |
| Exercícios | 32 |

**Pré-requisito:** módulos 5 e 6.

## Conceito

**O estorno é uma transação nova, que desfaz uma confirmada.** Ele tem código próprio, linha própria no
log e chave própria. Executa e confirma numa requisição; não existe estorno pendente.

O código de estorno é ligado ao código que ele desfaz, no registro:

```csharp
.AddBksTransaction<PaymentReversalInput, PaymentReversalEnvelope, PaymentRefunded>(PaymentReversal, transaction => transaction
    .Envelope((seed, input) => new PaymentReversalEnvelope(seed, input)).Executor<PaymentReversalExecutor>()
    .Reverses(Payment));
```

O código original é registrado antes, porque o motor confere a ligação na composição. O catálogo do
estorno precisa de `writes_log` ligado e de uma `spt` própria.

**O motor confere a original antes de chamar a `spt`.** As recusas têm origem `Engine`:

| Código | A original |
|---|---|
| `60600` | não existe, é de outro código ou de outro tenant |
| `60601` | é, ela mesma, um estorno |
| `60602` | não está confirmada |
| `60603` | já foi estornada |

Essa conferência vem antes da chave: o estorno recusado não grava a chave.

**A `spt` do estorno marca a original.** A `wallet.spt_payment_reversal` lê o NSU (número sequencial único)
da original em `p_context ->> 'reversal_of'`. No `Execute`, ela chama a `bks.spx_reverse_transaction`, que
grava `reversed_at` e `reversal_transaction_id` na original, e devolve o valor ao saldo. A original
continua com status `C`.

No exemplo, a rota é `POST /wallet/payments/{id}/reverse`, com o NSU da original na rota. O corpo é um
objeto vazio, `{}`, porque a entrada do estorno não tem campo.

## Demonstração

Rode, no `.http` da API, o bloco "Estorno" a partir de "Estorno da pendente" até a "Recuperação da original
estornada". A pendente recusa com `60602`, a confirmada estorna com `200`, o segundo estorno recusa com
`60603`, e a recuperação traz `Reversed`.

```http
POST {{api}}/wallet/payments/{{pagamentoEstornado.response.body.$.transaction_id}}/reverse
Content-Type: application/json
X-User-Id: u-1
X-Device-Id: dev-1
Idempotency-Key: est-002

{}
```

Abra o `TransactionEndpoints.MapReversal` e mostre que a rota monta o `BksTransactionKey` com o NSU da rota
e o código original, `WALLET.PAYMENT`.

## Exercícios

Crie a conta do módulo:

```sql
INSERT INTO wallet.account (tenant_id, account_id, password_hash, balance)
VALUES ('demo', 'acc-t07', crypt('treino', gen_salt('bf')), 1000.00)
ON CONFLICT ON CONSTRAINT pk_account DO UPDATE SET balance = 1000.00, reserved = 0;
```

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-User-Id: u-1` e `X-Device-Id: dev-1`. Os estornos levam
`Content-Type: application/json` e o corpo `{}`.

**Exercício 1 — o estorno da pendente.** Reserve 250,00 da `acc-t07` com a chave `m07-{{s}}-o1` e
`# @name o1`. Estorne o `o1` com a chave `m07-{{s}}-e1`. Anote o código e conte as chaves de estorno:

```sql
SELECT count(*) FROM bks.idempotency
 WHERE tenant_id = 'demo' AND channel = 'wallet' AND idempotency_key = 'm07-a1-e1';
```

**Exercício 2 — o estorno sem chave.** Confirme o `o1` com a chave `m07-{{s}}-o1`. Estorne o `o1` sem o
cabeçalho `Idempotency-Key`. Anote os códigos.

**Exercício 3 — o estorno.** Estorne o `o1` com a chave `m07-{{s}}-e2` e `# @name e2`. Anote o corpo. Leia o
saldo da `acc-t07` e as duas linhas do log:

```sql
SELECT transaction_id, transaction_code, status, reversed_at IS NOT NULL AS marked,
       reversal_transaction_id, reversal_of
  FROM bks.business_log
 WHERE tenant_id = 'demo' AND idempotency_key IN ('m07-a1-o1', 'm07-a1-e2');
```

**Exercício 4 — o reenvio e o segundo estorno.** Reenvie o estorno com a chave `m07-{{s}}-e2`. Depois
estorne o `o1` com uma chave nova, `m07-{{s}}-e3`. Anote as duas respostas.

**Exercício 5 — a recuperação.** Recupere o `o1` por `GET /wallet/payments/{id}`. Anote `status`,
`allowed_actions` e `reversal_transaction_id`. Depois recupere pelo NSU do estorno, o `transaction_id` do
`e2`, na mesma rota. Anote a resposta.

**Exercício 6 — a original que não serve.** Estorne o NSU 999999999 com a chave `m07-{{s}}-e4`. Depois
estorne o NSU do próprio estorno `e2`, com a chave `m07-{{s}}-e5`. Anote os dois códigos.

## Gabarito

**Exercício 1.** `422` com `60602`, tipo `Business`. A contagem dá `0`: o motor conferiu a original antes
da guarda da chave.

**Exercício 2.** `422` com `40007`, tipo `Contract`, e `60999`. O catálogo declara `uses_idempotency` para o
código de estorno, como para o pagamento.

**Exercício 3.** `200` com `transaction_id` igual ao NSU do estorno, `account_id` igual a `acc-t07` e
`amount` igual a 250. O saldo volta a 1000,00. A consulta devolve duas linhas. A original,
`WALLET.PAYMENT`, tem `status` `C`, `marked` verdadeiro e `reversal_transaction_id` igual ao NSU do estorno.
O estorno, `WALLET.PAYMENT.REVERSAL`, tem `status` `C`, `marked` falso e `reversal_of` igual ao NSU da
original.

**Exercício 4.** O reenvio volta `200` com o mesmo corpo do exercício 3, e o saldo não muda. O estorno com a
chave nova volta `422` com `60603`: a original já foi estornada.

**Exercício 5.** O `o1` volta `200` com `status` igual a `Reversed`, `allowed_actions` vazio e
`reversal_transaction_id` igual ao NSU do estorno. O NSU do estorno volta `422` com `60706`: a rota recupera
pelo código `WALLET.PAYMENT`, e o estorno é de outro código.

**Exercício 6.** Os dois voltam `422` com `60600`. O 999999999 não existe. O NSU do estorno existe, mas é do
código `WALLET.PAYMENT.REVERSAL`, e a rota monta a original com `WALLET.PAYMENT`.
