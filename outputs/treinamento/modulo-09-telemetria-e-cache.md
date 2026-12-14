# Módulo 9 — Telemetria e cache de idempotência

**Objetivo:** ler no painel do .NET Aspire o trace de uma transação, do span da rota à chamada da `spt`, e
usar a telemetria para ver quem respondeu um reenvio: o cache ou o banco.

**Duração estimada:** 60 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 12 |
| Preparação do painel | 8 |
| Demonstração | 8 |
| Exercícios | 32 |

**Pré-requisito:** módulos 1 a 8 e o Docker instalado.

## Conceito

**A telemetria se compõe num lugar só.** O host chama `AddBksEngineTelemetry` depois do `AddBksEngine`. A
chamada cria os providers de traces, métricas e log do OpenTelemetry e exporta pelo OTLP (OpenTelemetry
Protocol). O endereço do coletor vem das variáveis `OTEL_*`.

A API de exemplo faz isso em `SampleTelemetry.AddSampleTelemetry` e acrescenta a fonte e o medidor dela,
`Bks.Engine.Sample.Api`. O nome do serviço vem de `Sample:Telemetry:ServiceName`, `bks-engine-sample-api`
por padrão.

**Cada rota abre um span da API**, pelo filtro `Traced`. O nome é o método e o modelo da rota, como
`POST /wallet/payments`. Os atributos são:

| Atributo | Valor |
|---|---|
| `sample.channel` | o canal do grupo, como `wallet` |
| `sample.transaction.code` | o código, como `WALLET.PAYMENT` |
| `sample.operation` | `execute`, `execute_pending`, `evaluate`, `confirm`, `cancel`, `recover`, `recover_by_key`, `close_unknown` ou `reverse` |
| `sample.idempotency_key.present` | se o cabeçalho `Idempotency-Key` veio |
| `http.response.status_code` | o status devolvido |

O span da API termina em erro quando o status é 400 ou maior. O contador `sample.transaction.calls` conta
as chamadas pelos mesmos quatro atributos de canal, código, operação e status.

**Os spans do motor ficam embaixo do span da API:**

- `bks.session.open`, a abertura da sessão;
- o span da operação, como `bks.transaction.execute_pending`, com o código, o canal e o NSU (número
  sequencial único) em `bks.transaction.id`;
- as etapas `step.10`, validação, `step.20`, guarda da chave, `step.40`, executor, e `step.50`,
  pós-processamento;
- `bks.idempotency.check`, com a chave em `bks.idempotency.key` e o desfecho em `bks.idempotency.outcome`:
  `registered`, `replayed`, `in_progress` ou `key_conflict`;
- `CALL {spt}`, uma por chamada de `spt`, com a ação em `bks.transaction.action`.

A falha termina o span da operação em erro, com um evento `bks.error` por erro. Quando o crítico falha e o
motor desfaz a transação, o span da operação ganha o evento `bks.reversal.automatic`.

**A chave vai crua ao trace.** Quem lê os traces pode reenviar a chave e receber a primeira resposta. O
acesso ao painel de traces merece o mesmo cuidado que o acesso ao banco.

**O cache em memória do exemplo responde o reenvio sem ir ao banco.** O `InMemoryIdempotencyCache` fica
desligado por padrão. Ligado, o endpoint grava nele o sucesso de cada chamada com chave. O motor só lê. O
span `bks.idempotency.check` diz quem respondeu, em `bks.idempotency.cache.outcome`: `hit`, `miss` ou
`failed`.

O cache não guarda a recusa, nem a pendente: a recusa e a chave aguardando decisão seguem respondidas pelo
banco. Ele some quando a API reinicia.

## Preparação do painel

Suba o painel do .NET Aspire, que recebe OTLP na porta 4317:

```
docker run --rm -d -p 18888:18888 -p 4317:18889 --name aspire-dashboard mcr.microsoft.com/aspire/dashboard:latest
```

Leia o token de login com `docker logs aspire-dashboard` e abra `http://localhost:18888`. Reinicie a API
para ela começar a exportar.

## Demonstração

Rode "Pagamento pendente: reserva 100,00 da acc-001" no `.http` da API, com uma chave nova. No painel,
abra Traces e escolha o trace `POST /wallet/payments`.

Mostre a árvore: o span da API, a abertura da sessão, o `bks.transaction.execute_pending`, as etapas e o
`CALL wallet.spt_payment`, que aparece duas vezes, uma para o `Validate` e outra para o `Execute`. Abra o
`bks.idempotency.check` e mostre a chave crua no atributo.

## Exercícios

Crie a conta do módulo:

```sql
INSERT INTO wallet.account (tenant_id, account_id, password_hash, balance)
VALUES ('demo', 'acc-t09', crypt('treino', gen_salt('bf')), 1000.00)
ON CONFLICT ON CONSTRAINT pk_account DO UPDATE SET balance = 1000.00, reserved = 0;
```

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-User-Id: u-1` e `X-Device-Id: dev-1`.

**Exercício 1 — o trace da pendente.** Reserve 20,00 da `acc-t09` com a chave `m09-{{s}}-p1`. No trace,
anote o `sample.operation` e o `sample.idempotency_key.present` do span da API, o
`bks.idempotency.outcome` e o `bks.transaction.id`.

**Exercício 2 — o reenvio sem cache.** Reenvie a mesma chave. Anote o `bks.idempotency.outcome` e conte os
spans `CALL wallet.spt_payment` do trace novo.

**Exercício 3 — a recusa da validação.** Reserve valor zero com a chave `m09-{{s}}-p2`. No trace, anote o
status do span da API, o `bks.error.code` do evento `bks.error` e se existe o span `bks.idempotency.check`.

**Exercício 4 — o crítico que falha.** Pague com recibo 30,00 da `acc-t09` e `"fail_receipt": true`, com a
chave `m09-{{s}}-r1`. No span `bks.transaction.execute`, anote os eventos e os códigos de erro.

**Exercício 5 — o contador.** Em Metrics, abra o instrumento `sample.transaction.calls` do serviço
`bks-engine-sample-api`. Filtre por `sample.operation` igual a `execute_pending` e anote os valores de
`http.response.status_code` que aparecem.

**Exercício 6 — o cache ligado.** Pare a API e suba de novo com o cache, a partir de `app/dotnet/`:

```
Sample__IdempotencyCache__Enabled=true dotnet run --project samples/Bks.Engine.Sample.Api
```

Cadastre `{ "name": "Gil Prado", "birth_date": "1991-01-01" }` em `POST /gym/students` duas vezes, com a
chave `m09-{{s}}-gil`. Anote o `transaction_id` das duas e o `bks.idempotency.cache.outcome` de cada trace.

**Exercício 7 — o cache que esquece.** Reinicie a API, ainda com o cache ligado. Reenvie a chave
`m09-{{s}}-gil`. Anote o `transaction_id` e o `bks.idempotency.cache.outcome`. Depois reenvie a chave
`m09-{{s}}-p1`, da pendente, e anote o mesmo atributo.

## Gabarito

**Exercício 1.** `sample.operation` igual a `execute_pending` e `sample.idempotency_key.present` verdadeiro.
`bks.idempotency.outcome` igual a `registered`. O `bks.transaction.id` é o mesmo `transaction_id` da
resposta.

**Exercício 2.** `bks.idempotency.outcome` igual a `replayed`. Não há span `CALL wallet.spt_payment`: o
reenvio da chave aguardando decisão sai do banco, sem chamar a `spt`.

**Exercício 3.** O span da API termina em erro, com `http.response.status_code` igual a 422. O evento
`bks.error` traz `bks.error.code` igual a 62106. Não há `bks.idempotency.check`: a validação recusou antes
da guarda da chave.

**Exercício 4.** O span tem o evento `bks.reversal.automatic`, com o desfecho do desfazer, e eventos
`bks.error` com 62107 e 50205. O trace mostra ainda um `CALL wallet.spt_payment` a mais, o do `Cancel`.

**Exercício 5.** Aparecem 200, das reservas, e 422, da recusa de valor zero. O contador não leva NSU, chave
nem usuário: atributo de métrica é de conjunto fechado.

**Exercício 6.** Os dois `200` trazem o mesmo `transaction_id`. O primeiro trace tem
`bks.idempotency.cache.outcome` igual a `miss` e `bks.idempotency.outcome` igual a `registered`. O segundo
tem `hit` e `replayed`: a memória respondeu, sem consultar a chave no banco.

**Exercício 7.** O aluno volta `200` com o mesmo `transaction_id`, e o atributo é `miss`: o cache sumiu com o
processo, e o banco respondeu igual. A pendente também dá `miss`: o endpoint da pendente não aquece o cache,
e a chave aguardando decisão vai sempre ao banco.
