# Módulo 4 — Validação da entrada e avaliação sem gravar

**Objetivo:** registrar uma validação que recusa antes do banco e usar a avaliação para perguntar se uma
transação passaria, sabendo até onde ela vai.

**Duração estimada:** 45 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 10 |
| Demonstração | 7 |
| Exercícios | 28 |

**Pré-requisito:** módulos 1 a 3.

## Conceito

O registro do código aceita duas etapas opcionais, além do executor: a validação e o pós-processamento.
O motor as roda numa ordem fixa: validação, guarda da chave, executor e pós-processamento. Este módulo
cobre a validação; o pós-processamento fica para o módulo 8.

**A validação olha só a entrada.** Ela deriva de `BksValidationStep<TIn>` e implementa `ValidateAsync`,
que devolve `BksResult<bool>`. Roda depois do contrato do catálogo e antes da chave. Não lê o banco nem
chama sistema externo.

A recusa da validação não grava chave, log nem trilha, e a `spt` não é chamada. A mesma chave pode ser
reenviada depois com a entrada certa.

No exemplo, o `WALLET.PAYMENT` registra `.Validation<PaymentValidation>()`, e o `WALLET.PAYMENT.RECEIPT`
registra `.Validation<ReceiptPaymentValidation>()`. As duas recusam o valor que não é positivo com `62106`,
origem `Application`.

**A avaliação responde se a transação passaria, sem executá-la.** O `EvaluateAsync` percorre o contrato, a
validação, o `Validate` da `spt` e a regra, e para aí. Devolve `true`, ou a mesma coleção de erros que a
execução devolveria até a regra.

A avaliação não exige chave e não grava nada: nem chave, nem log, nem pós-processamento. A `spt` recebe só
a ação `Validate`, sem o bit de registro.

**A avaliação não vê o que só o `Execute` confere.** Na `wallet.spt_payment`, o saldo livre é conferido no
`Execute`, ao reservar. A avaliação de um valor maior que o saldo devolve `true`, e a execução recusa
depois.

## Demonstração

Rode, no `.http` da API, as duas avaliações e o pagamento de valor negativo:

```http
POST {{api}}/wallet/payments/evaluate
Content-Type: application/json
X-User-Id: u-1
X-Device-Id: dev-1

{ "account_id": "acc-001", "amount": 0 }
```

A de valor zero volta `422` com `62106`. A de 100,00 volta `200` com `true`. O pagamento de -5,00 volta
`422` com `62106`, sem chegar ao banco. Abra o `WalletModule` e mostre o `.Validation<PaymentValidation>()`
no registro e o `MapEvaluation` na rota.

## Exercícios

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-User-Id: u-1` e `X-Device-Id: dev-1`.

**Exercício 1 — a validação não toca a chave.** Mande `POST /wallet/receipt-payments` com
`{ "account_id": "acc-002", "amount": 0 }` e a chave `m04-{{s}}-rec`. Anote o código. Depois rode:

```sql
SELECT count(*) FROM bks.idempotency
 WHERE tenant_id = 'demo' AND channel = 'wallet' AND idempotency_key = 'm04-a1-rec';
```

**Exercício 2 — a mesma chave, agora certa.** Reenvie a chave `m04-{{s}}-rec` com `amount` 2.00. Anote o
status e o `amount` da resposta.

**Exercício 3 — a avaliação não grava.** Rode a contagem abaixo, avalie
`{ "account_id": "acc-002", "amount": 5.00 }` em `POST /wallet/payments/evaluate` e rode a contagem de novo:

```sql
SELECT (SELECT count(*) FROM bks.business_log WHERE tenant_id = 'demo') AS log_rows,
       (SELECT count(*) FROM bks.idempotency WHERE tenant_id = 'demo') AS keys;
```

Anote a resposta da avaliação e as duas contagens.

**Exercício 4 — o limite da avaliação.** Avalie `{ "account_id": "acc-002", "amount": 100000.00 }`. Depois
mande o mesmo corpo em `POST /wallet/payments`, com a chave `m04-{{s}}-alto`. Compare as duas respostas e
explique a diferença.

**Exercício 5 — a conta que não existe.** Avalie `{ "account_id": "acc-999", "amount": 10.00 }`. Anote a
resposta e diga em que etapa a conta seria conferida.

**Exercício 6 — o contrato vem antes da validação.** Avalie `{ "account_id": "", "amount": 0 }`. Anote os
códigos e diga por que o `62106` não aparece.

## Gabarito

**Exercício 1.** `422` com `62106`, tipo `Business`, sozinho. A contagem dá `0`: a validação recusou antes
da guarda da chave.

**Exercício 2.** `200` com `amount` igual a 2 e um `transaction_id`. A chave estava livre, e o pagamento com
recibo debitou 2,00 da `acc-002` de uma vez.

**Exercício 3.** `200` com `true`. As duas contagens são iguais antes e depois: a avaliação não grava log
nem chave.

**Exercício 4.** A avaliação volta `200` com `true`. O pagamento volta `422` com `62104`, "A conta não existe
ou não tem saldo livre para o pagamento". O `Validate` da `wallet.spt_payment` só confere se o valor é
positivo; o saldo livre é conferido no `Execute`, e a avaliação para antes dele.

**Exercício 5.** `200` com `true`. A conta é conferida no `Execute` da `spt`, junto com o saldo livre, e a
avaliação não chega lá.

**Exercício 6.** `422` com `40005`, tipo `Contract`, e `60999`. O `input_schema` exige `account_id` com ao
menos um caractere. O contrato roda antes da validação, e a recusa dele encerra a chamada.
