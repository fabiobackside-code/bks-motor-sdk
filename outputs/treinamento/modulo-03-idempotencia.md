# Módulo 3 — Idempotência: o reenvio pela chave

**Objetivo:** prever a resposta de um reenvio pela mesma `Idempotency-Key`, no sucesso, na recusa e no
conflito de código, e conferir o estado da chave no banco.

**Duração estimada:** 50 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 12 |
| Demonstração | 8 |
| Exercícios | 30 |

**Pré-requisito:** módulos 1 e 2.

## Conceito

**O reenvio de uma chave concluída devolve a resposta da primeira chamada.** Ele não chama o executor nem
a `spt` e não grava log. O cliente recebe o mesmo `transaction_id`, ou o mesmo erro, sem marca de que foi
um reenvio.

O motor só confere a chave, não o corpo. Um reenvio com outro corpo, desde que válido no contrato, também
recebe a primeira resposta.

A resposta depende do estado da chave em `bks.idempotency`:

| Estado | O reenvio recebe |
|---|---|
| `2` concluída com sucesso | o mesmo valor e o mesmo `transaction_id` |
| `3` concluída com erro | o mesmo erro, com o mesmo código |
| `1` em andamento | `40010`: a primeira chamada ainda roda |
| `4` aguardando decisão | a saída do `Execute` da pendente |

**A chave é do canal.** A chave primária é o tenant, o canal e a chave. A mesma chave no canal `gym` e no
canal `clinic` são duas chaves diferentes.

**A chave é de um código só.** No mesmo canal, a chave registrada por um código e reenviada por outro
recusa com `40008`. No exemplo, o canal `wallet` tem três códigos com chave: `WALLET.PAYMENT`,
`WALLET.PAYMENT.RECEIPT` e `WALLET.PAYMENT.REVERSAL`.

**A chave é de quem a gera.** O motor não a prende ao usuário. Outro usuário do mesmo canal que reenvia a
chave recebe a primeira resposta. Por isso a chave precisa ser imprevisível, como um GUID (identificador
global único) gerado pelo cliente a cada operação.

**O cache fica na frente do banco.** O consumidor pode registrar um `IBksIdempotencyCache`. O motor só lê
o cache, e quem o aquece é o consumidor. O exemplo traz o `InMemoryIdempotencyCache`, desligado por
padrão; o módulo de telemetria o liga e mostra quem respondeu.

## Demonstração

Rode, no `.http` da API, as duas chamadas "Reenvio: cadastrar aluno". As duas usam a chave fixa
`reenvio-aluno-001`. A segunda devolve o mesmo `transaction_id` da primeira, e `gym.student` não ganha
linha nova.

Mostre o `TransactionEndpoints.MapTransaction`: a rota lê o cabeçalho e passa a chave ao
`ExecuteAsync` da sessão. A rota não decide nada sobre o reenvio; o motor decide.

## Exercícios

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-User-Id: u-1` e `X-Device-Id: dev-1`.

**Exercício 1 — o mesmo aluno duas vezes.** Cadastre `{ "name": "Rui Prado", "birth_date": "1990-07-07" }`
duas vezes com a chave `m03-{{s}}-rui`. Compare os dois `transaction_id`. Depois rode:

```sql
SELECT count(*) FROM gym.student WHERE tenant_id = 'demo' AND name = 'Rui Prado';
```

**Exercício 2 — outro corpo, mesma chave.** Reenvie a chave `m03-{{s}}-rui` com
`{ "name": "Rui Prado Filho", "birth_date": "1990-07-07" }`. Anote o `transaction_id` e confira o nome
gravado:

```sql
SELECT s.name FROM gym.student AS s
  JOIN bks.business_log AS b ON b.tenant_id = s.tenant_id AND b.transaction_id = s.transaction_id
 WHERE b.tenant_id = 'demo' AND b.idempotency_key = 'm03-a1-rui';
```

**Exercício 3 — o reenvio da recusa.** Cadastre um aluno de 6 anos com a chave `m03-{{s}}-crianca`. Reenvie
a mesma chave com um aluno adulto. Anote os dois códigos e o estado da chave:

```sql
SELECT status, error ->> 'code' AS code FROM bks.idempotency
 WHERE tenant_id = 'demo' AND channel = 'gym' AND idempotency_key = 'm03-a1-crianca';
```

**Exercício 4 — outro usuário.** Reenvie a chave `m03-{{s}}-rui` com `X-User-Id: u-9`. Anote o status e o
`transaction_id`.

**Exercício 5 — a mesma chave em outro canal.** Cadastre o médico
`{ "registry": "CRM-SP-{{s}}03", "name": "Dra. Rui" }` em `POST /clinic/doctors`, com a chave
`m03-{{s}}-rui` e `X-Approver-Id: sup-1`. Anote o status.

**Exercício 6 — a chave de outro código.** Pague com recibo em `POST /wallet/receipt-payments`, com
`{ "account_id": "acc-002", "amount": 1.00 }` e a chave `m03-{{s}}-pag`. Depois mande
`POST /wallet/payments` com o mesmo corpo e a mesma chave. Anote os dois resultados.

## Gabarito

**Exercício 1.** Os dois `200` trazem o mesmo `transaction_id`. A contagem dá `1`: o reenvio não chamou a
`spt`.

**Exercício 2.** `200` com o mesmo `transaction_id` do exercício 1. O nome gravado continua `Rui Prado`. O
motor não compara o corpo do reenvio com o da primeira chamada.

**Exercício 3.** As duas chamadas voltam `422` com `62201`. A consulta devolve `status` igual a `3` e `code`
igual a `62201`. O reenvio do aluno adulto não roda a regra: devolve o erro gravado na chave.

**Exercício 4.** `200` com o mesmo `transaction_id`. A chave não é do usuário; quem a conhece recebe a
primeira resposta.

**Exercício 5.** `200` com um `transaction_id` novo. A chave do canal `clinic` é outra chave, mesmo com o
mesmo texto.

**Exercício 6.** O pagamento com recibo volta `200` e debita 1,00 da `acc-002`. O pagamento seguinte volta
`422` com `40008`, tipo `Contract`, e `60999`. A chave já pertence a `WALLET.PAYMENT.RECEIPT` no canal
`wallet`, e o motor recusa antes de reservar qualquer valor.
