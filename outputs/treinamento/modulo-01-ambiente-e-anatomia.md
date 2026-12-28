# Módulo 1 — O ambiente e a anatomia de uma chamada

**Objetivo:** subir o PostgreSQL e a API de exemplo, reconhecer o esquema `bks` e o catálogo, fazer o
primeiro depósito e ler a resposta do motor, no sucesso e na recusa.

**Duração estimada:** 60 minutos.

| Bloco | Minutos |
|---|---|
| Conceito | 12 |
| Preparação do ambiente | 13 |
| Demonstração | 10 |
| Exercícios | 25 |

**Pré-requisito:** SDK do .NET 10 e Docker com o `docker compose`. Os caminhos partem de
`app/dotnet/samples/Bks.Engine.Sample.Api/` no repositório do motor.

## Conceito

**O `Bks.Engine` é uma biblioteca, não um serviço.** A aplicação registra o motor com `AddBksEngine`,
abre uma sessão por tenant e pede a transação pelo código, como `WALLET.DEPOSIT`. O motor não tem host,
rota nem tela.

**A sessão resolve quem chama.** `OpenSessionAsync` recebe um `BksSessionRequest` com tenant, usuário,
canal e o resto do contexto. Três portas da aplicação respondem na abertura:

| Porta | Responde |
|---|---|
| `IBksTenantDirectory` | a conexão do banco do tenant |
| `IBksIdentityResolver` | a identidade confirmada: tenant e usuário |
| `IBksAuthorizer` | se a identidade pode chamar o código |

`AddBksEngine` falha na subida se faltar banco, tenant, identidade ou autorização. Não há padrão que
confie no host.

**A transação nasce no banco.** Cada código é uma linha de `bks.transactionCatalog`, com o modo, a
procedure e o layout da entrada e da saída. O C# só registra a transação que tem etapa em código, assunto
do módulo 4.

**O esquema `bks` tem duas tabelas.**

| Objeto | Para quê |
|---|---|
| `bks.transactionCatalog` | as transações por código e versão |
| `bks.transactionLog` | o log de negócio e a chave de idempotência, na mesma linha |
| `bks.sqTransactionLog` | a sequence que dá o número de autorização |
| `tgTransactionLogGuard` | o gatilho que recusa commit com a transação em andamento |

O número de autorização é o NSU (número sequencial único) que o log dá a cada transação gravada. Ele volta
em `authorizationCode`. Os nomes do esquema não têm sublinhado e não usam aspas, então o PostgreSQL os guarda
em minúsculas: `\dt bks.*` mostra `transactioncatalog`.

**A API de exemplo é só para teste manual.** Ela confia no cabeçalho para identidade e autorização: não use
como modelo de segurança. O usuário `blocked` é o único que o autorizador dela recusa.

| Cabeçalho | Vai para |
|---|---|
| `X-Tenant` | o tenant da sessão; a conexão vem de `Tenants` no `appsettings.json` |
| `X-User` | o usuário |
| `X-Channel` | o canal; o padrão é `api` |
| `X-Approver`, `X-Device`, `X-Reference-Date`, `X-Correlation-Id` | o contexto da transação |
| `X-Agency` | o espaço do cliente, como `{"agency": "12"}` |
| `Idempotency-Key` | a chave das chamadas que gravam |

| Rota | Chama |
|---|---|
| `POST /transactions/{code}` | `ExecuteAsync`: fase única ou preparação |
| `POST /queries/{code}` | `QueryAsync` |
| `POST /prepared/confirm?authorizationCode=&key=` | `ConfirmAsync` |
| `POST /prepared/undo?authorizationCode=&key=` | `UndoAsync` |
| `GET /prepared?limit=` | `ListPreparedAsync` |
| `POST /reversals/{code}/{authorizationCode}` | `ReverseAsync` |
| `GET /transactions?authorizationCode=&key=` | `FindTransactionAsync` |

**A resposta de sucesso** traz `authorizationCode`, `status`, `isReplay`, `postProcessingFailed` e
`output`. **A de erro** traz a lista `errors`, e cada item tem `kind`, `code`, `message` e `field`. A API
escolhe o status HTTP pelo tipo do primeiro erro:

| `kind` | Status |
|---|---|
| `Input` | 400 |
| `Access` | 403 |
| `Conflict` | 409 |
| `Business` | 422 |
| `Infrastructure` | 503 |

Os códigos do motor são texto, como `KEY.REQUIRED`. Os de negócio vêm da procedure, como `AMOUNT.LIMIT`.

## Preparação do ambiente

1. Suba o banco. O contêiner roda os scripts de `app/sql/postgresql` e depois `Sql/900-sample.sql`, que
   cria a carteira, as contas e as quatro linhas do catálogo:

```bash
docker compose -p bkssample up -d
```

2. Suba a API, que escuta em `http://localhost:5080`:

```bash
dotnet run --launch-profile Bks.Engine.Sample.Api
```

3. Abra o `psql` dentro do contêiner, num segundo terminal da mesma pasta:

```bash
docker compose -p bkssample exec postgres psql -U postgres -d bks
```

O banco escuta só em `127.0.0.1:5433` e aceita conexão sem senha. Para recomeçar do zero, use
`docker compose -p bkssample down -v`.

As contas criadas são `001` com saldo 1000 e `002` com saldo 50 no tenant `banco1`, e `001` com saldo 300
no tenant `banco2`.

## Demonstração

Mostre o `Program.cs` da API: o registro tem banco, sistema de origem, as três portas e uma transação com
etapa em código.

```csharp
builder.Services.AddBksEngine(engine => engine
    .UsePostgreSql()
    .SourceSystem("bks-engine-sample")
    .Tenants<ConfiguredTenants>()
    .Identity<DeclaredIdentity>()
    .Authorization<AllowAll>()
    .Transaction("CARD.PAYMENT", static payment => payment
        .Step<UndoNeedsReason>()
        .Step<PaymentLog>()));
```

Mostre o `TransactionEndpoints.WithSessionAsync`: cada requisição abre uma sessão com os cabeçalhos,
lê o corpo e chama a sessão. A rota não decide nada; só traduz o resultado para HTTP.

Rode no `Bks.Engine.Sample.Api.http` a chamada "Depósito em fase única" e depois "Consulta de saldo".

## Exercícios

```http
@api = http://localhost:5080
@s = a1
```

Todas as chamadas levam `X-Tenant: banco1`, `X-User: ana`, `X-Channel: caixa` e
`Content-Type: application/json`, salvo quando o exercício diz outro valor. Se repetir o módulo no mesmo
banco, troque o sufixo `a1` das chaves.

**Exercício 1 — o catálogo.** No `psql`, liste as linhas do catálogo:

```sql
SELECT code, version, mode, procedureName, requiresCode, reverses, isCurrent FROM bks.transactionCatalog ORDER BY code;
```

Anote o modo de cada código e qual deles tem `requiresCode` verdadeiro.

**Exercício 2 — o primeiro depósito.** Mande `POST {{api}}/transactions/WALLET.DEPOSIT` com a chave
`m01-{{s}}-dep` e o corpo `{"account":"001","amount":100}`. Anote o status HTTP, o `authorizationCode`, o
`status` e o `output`.

**Exercício 3 — a consulta.** Mande `POST {{api}}/queries/WALLET.BALANCE` com `{"account":"001"}`, sem
chave. Anote o `authorizationCode` e o saldo. Depois rode:

```sql
SELECT count(*) FROM bks.transactionLog WHERE transactionCode = 'WALLET.BALANCE';
```

**Exercício 4 — a recusa de negócio.** Deposite `{"account":"001","amount":20000}` com a chave
`m01-{{s}}-alto`. Anote o status HTTP, o `kind` e o `code`.

**Exercício 5 — a linha do log.** Leia o depósito do exercício 2 por `GET {{api}}/transactions?key=m01-{{s}}-dep`.
Anote o `status`, o `input` e o valor de `authorizationCode` dentro de `context`.

**Exercício 6 — o outro tenant.** Consulte o saldo da conta `001` com `X-Tenant: banco2`. Depois troque o
tenant para `banco9`.

**Exercício 7 — o usuário barrado.** Consulte o saldo com `X-User: blocked`. Depois tire o cabeçalho
`X-User`.

**Exercício 8 — o código errado.** Mande `POST {{api}}/transactions/WALLET.BALANCE` com a chave
`m01-{{s}}-errado` e `{"account":"001"}`. Depois mande `POST {{api}}/transactions/WALLET.NOPE` com a chave
`m01-{{s}}-nope` e `{}`.

## Gabarito

**Exercício 1.** `WALLET.DEPOSIT` e `WALLET.DEPOSIT.REVERSE` são `SinglePhase`, `WALLET.BALANCE` é `Query` e
`CARD.PAYMENT` é `TwoPhase`. Só `CARD.PAYMENT` tem `requiresCode` verdadeiro, porque a API registra etapas
em código para ele. `WALLET.DEPOSIT.REVERSE` tem `reverses` igual a `WALLET.DEPOSIT`. As quatro estão na
versão 1, corrente.

**Exercício 2.** `200`, um `authorizationCode` numérico, `status` igual a `Succeeded`, `isReplay` falso e
`output` com o saldo novo: `{"balance":1100}` num banco recém-criado.

**Exercício 3.** `200` com `authorizationCode` nulo e o saldo de agora, com o bloqueado: `{"balance":1100,"blocked":0}`
num banco recém-criado. A contagem dá `0`: a consulta não grava log nem pede chave, e roda numa transação
somente leitura.

**Exercício 4.** `422`, `kind` igual a `Business` e `code` igual a `AMOUNT.LIMIT`, que a procedure devolveu
em `pError`. O saldo não muda.

**Exercício 5.** `status` igual a `Succeeded` e `input` igual à entrada recebida. Dentro de `context`,
`authorizationCode` é nulo: o log grava o contexto do momento do registro, antes de o número existir. O
número é a própria chave da linha.

**Exercício 6.** Com `banco2`, `200` e saldo 300: a mesma conta `001` é outra conta em outro tenant. Com
`banco9`, `403` com `SAMPLE.TENANTUNKNOWN`, a recusa da porta de tenants da API de exemplo.

**Exercício 7.** Com `blocked`, `403` com `ACCESS.DENIED`, do motor, depois que o autorizador negou. Sem
`X-User`, `403` com `SAMPLE.USERREQUIRED`, da porta de identidade da API.

**Exercício 8.** O primeiro volta `503` com `CATALOG.MODEMISMATCH`: consulta roda por `QueryAsync`, e não
por `ExecuteAsync`. O segundo volta `503` com `CATALOG.CODENOTFOUND`. Os dois erros de catálogo são do
tipo `Infrastructure`, por isso o `503`: é a configuração que está errada, não o pedido do cliente.
