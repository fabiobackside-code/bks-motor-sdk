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
abre uma sessão por tenant e pede a transação pelo código, um inteiro maior que zero, como `1001`. O motor
não tem host, rota nem tela.

**A sessão resolve quem chama.** `OpenSessionAsync` recebe um `BksSessionRequest` com tenant, usuário,
canal e o resto do contexto. Três portas da aplicação respondem na abertura:

| Porta | Responde |
|---|---|
| `IBksTenantDirectory` | a conexão do banco do tenant |
| `IBksIdentityResolver` | a identidade confirmada: tenant e usuário |
| `IBksAuthorizer` | se a identidade pode chamar o código |

`AddBksEngine` falha na subida se faltar banco, tenant, identidade ou autorização. Não há padrão que
confie no host.

**A transação nasce no banco.** Cada código é uma linha de `bks.transactionCatalog`, com a tag, o modo, a
procedure e o layout da entrada e da saída. A tag, como `WALLET.DEPOSIT`, é só a descrição para quem lê:
não tem formato, não precisa ser única e não localiza a linha. O C# só registra a transação que tem etapa em
código, assunto do módulo 4.

**A transação de banco é da procedure.** Numa gravação, o motor confere a entrada e manda uma `CALL` só à
procedure da linha. A procedure abre o estado com `bks.spxTransactionOpen`, faz o efeito, fecha o estado com
`bks.spxTransactionClose` e roda o `COMMIT`. O motor não abre transação de banco e não comita.

**O esquema `bks` tem três tabelas.**

| Objeto | Para quê |
|---|---|
| `bks.transactionCatalog` | as transações por código e versão |
| `bks.transactionLog` | o log de negócio e a chave de idempotência, na mesma linha |
| `bks.transactionDecisionMark` | a marca da decisão em andamento numa transação de duas fases; vazia fora dela |
| `bks.sqTransactionLog` | a sequence que dá o número de autorização |
| `tgTransactionLogGuard` | o gatilho que recusa o commit com a transação ainda em `Running` |
| `tgTransactionDecisionGuard` | o gatilho que recusa o commit com a marca de decisão ainda presente |

Os dois gatilhos são adiados até o commit. Eles barram a procedure que sai antes de fechar o estado.

O número de autorização é o NSU (número sequencial único) que o log dá a cada transação gravada. Ele volta
em `authorizationCode`. Os nomes do esquema não têm sublinhado e não usam aspas, então o PostgreSQL os guarda
em minúsculas: `\dt bks.*` mostra `transactioncatalog`.

**A API de exemplo é só para teste manual.** Ela confia no cabeçalho para identidade e autorização: não use
como modelo de segurança. O usuário `blocked` é o único que o autorizador dela recusa.

| Cabeçalho | Vai para |
|---|---|
| `X-Tenant` | o tenant da sessão; a conexão vem de `Tenants` no `appsettings.json` |
| `X-User` | o usuário; `blocked` é recusado pelo autorizador |
| `X-Channel` | o canal; o padrão é `api` |
| `X-Approver`, `X-Device`, `X-Reference-Date`, `X-Correlation-Id` | o contexto da transação |
| `X-Agency` | o espaço do cliente, como `{"agency": "12"}` |
| `Idempotency-Key` | a chave das chamadas que gravam |

O `{code}` das rotas é o código numérico da transação.

| Rota | Chama |
|---|---|
| `POST /transactions/{code}` | `ExecuteAsync`: tudo numa chamada; na linha `TwoPhase`, prepara e confirma de uma vez |
| `POST /prepared/{code}` | `PrepareAsync`: prepara a transação de duas fases |
| `POST /queries/{code}` | `QueryAsync` |
| `POST /prepared/confirm?authorizationCode=&key=` | `ConfirmAsync` |
| `POST /prepared/undo?authorizationCode=&key=` | `UndoAsync` |
| `GET /prepared?limit=` | `ListPreparedAsync` |
| `POST /reversals/{code}/{authorizationCode}` | `ReverseAsync` |
| `GET /transactions?authorizationCode=&key=` | `FindTransactionAsync` |

**A resposta de sucesso** traz `authorizationCode`, `status`, `isReplay`, `postProcessingFailed` e
`output`. **A de erro** traz a lista `errors`, e cada item tem `code`, `tag`, `kind`, `description`,
`field`, `source` e `stackTrace`:

```json
{"errors":[{"code":61001,"tag":"AMOUNT.LIMIT","kind":"Business","description":"Valor acima do limite do depósito.",
  "field":null,"source":"wallet.sptDeposit","stackTrace":null}]}
```

O `code` é numérico, e a `tag` é o mesmo erro em texto estável. O tipo sai da faixa do código:

| `kind` | Faixa | O que é |
|---|---|---|
| `Business` | 60000 a 69999 | a regra de negócio, que o usuário entende; o motor reserva 60000 a 60999, e a procedure e as etapas usam 61000 a 69999 |
| `System` | 40000 a 49999 | o resto: entrada fora do layout, chave, acesso, catálogo, duas fases, estorno e defeito |
| `Infrastructure` | 50000 a 59999 | só o recurso indisponível: banco fora, conexão caída, tempo esgotado |

A `source` diz de onde o erro veio: `Bks.Engine`, o nome da procedure ou o nome da classe da etapa em código.
O `stackTrace` vem só no erro nascido de exceção. A API de exemplo mostra os dois só no ambiente
`Development`, que é o do `dotnet run`; fora dele, os dois vêm nulos, porque expõem a estrutura interna.

A API escolhe o status HTTP pelo código do primeiro erro:

| Código | Status |
|---|---|
| 40101 a 40199, entrada | 400 |
| 40201 `KEY.REQUIRED` e 40203 `KEY.TOOLONG`, a chave acima de 200 caracteres | 400 |
| os demais de 40200 a 40299, chave, como 40202 `KEY.CONFLICT` | 409 |
| 40301 a 40399, acesso | 403 |
| 40501 `TWOPHASE.NOTFOUND` e 40601 `REVERSAL.ORIGINALNOTFOUND` | 404 |
| os demais de 40501 a 40699, duas fases e estorno | 409 |
| 60000 a 69999, negócio | 422 |
| 50000 a 59999, infraestrutura | 503 |
| qualquer outro, como o catálogo e o defeito | 500 |

Os códigos do motor estão em `BksErrorCodes`, com o número e a tag lado a lado: `BksErrorCodes.KeyRequired`
vale `40201`, e `BksErrorCodes.KeyRequiredTag` vale `KEY.REQUIRED`. Os de negócio vêm da procedure, como
`61001` `AMOUNT.LIMIT`.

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
etapa em código, a `1003`, o pagamento com cartão.

```csharp
builder.Services.AddBksEngine(engine => engine
    .UsePostgreSql()
    .SourceSystem("bks-engine-sample")
    .Tenants<ConfiguredTenants>()
    .Identity<DeclaredIdentity>()
    .Authorization<AllowAll>()
    .Transaction(1003, static payment => payment
        .Step<UndoNeedsReason>()
        .Step<PaymentLog>()));
```

Mostre o `SamplePorts.cs`: a porta de tenants e a de identidade criam `BksTenant` e `BksIdentity` com
inicializador de objeto, como `new BksIdentity { TenantId = request.TenantId, UserId = request.UserId }`.
Os dois tipos não têm construtor com parâmetros.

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
SELECT code, tag, version, mode, procedureName, requiresCode, reverses, isCurrent FROM bks.transactionCatalog ORDER BY code;
```

Anote a tag e o modo de cada código e qual deles tem `requiresCode` verdadeiro.

**Exercício 2 — o primeiro depósito.** Mande `POST {{api}}/transactions/1001` com a chave
`m01-{{s}}-dep` e o corpo `{"account":"001","amount":100}`. Anote o status HTTP, o `authorizationCode`, o
`status` e o `output`.

**Exercício 3 — a consulta.** Mande `POST {{api}}/queries/1002` com `{"account":"001"}`, sem
chave. Anote o `authorizationCode` e o saldo. Depois rode:

```sql
SELECT count(*) FROM bks.transactionLog WHERE transactionCode = 1002;
```

**Exercício 4 — a recusa de negócio.** Deposite `{"account":"001","amount":20000}` com a chave
`m01-{{s}}-alto`. Anote o status HTTP, o `code`, a `tag`, o `kind` e a `source`. Depois deposite
`{"account":"001","amount":0}` com a chave `m01-{{s}}-zero` e anote o `code`, a `tag` e o `field`.

**Exercício 5 — a linha do log.** Leia o depósito do exercício 2 por `GET {{api}}/transactions?key=m01-{{s}}-dep`.
Anote o `status`, o `transactionCode`, a `transactionTag`, o `input` e o valor de `authorizationCode` dentro
de `context`.

**Exercício 6 — o outro tenant.** Consulte o saldo da conta `001` com `X-Tenant: banco2`. Depois troque o
tenant para `banco9`.

**Exercício 7 — o usuário barrado.** Consulte o saldo com `X-User: blocked`. Depois tire o cabeçalho
`X-User`.

**Exercício 8 — o código errado.** Mande `POST {{api}}/transactions/1002` com a chave `m01-{{s}}-errado` e
`{"account":"001"}`. Depois mande `POST {{api}}/transactions/9999` com a chave `m01-{{s}}-nope` e `{}`. Por
fim, mande `POST {{api}}/transactions/WALLET.DEPOSIT` com a chave `m01-{{s}}-texto` e `{}`.

## Gabarito

**Exercício 1.** `1001` `WALLET.DEPOSIT` e `1004` `WALLET.DEPOSIT.REVERSE` são `SinglePhase`, `1002`
`WALLET.BALANCE` é `Query` e `1003` `CARD.PAYMENT` é `TwoPhase`. Só a `1003` tem `requiresCode` verdadeiro,
porque a API registra etapas em código para ela. A `1004` tem `reverses` igual a `1001`. As quatro estão na
versão 1, corrente.

**Exercício 2.** `200`, um `authorizationCode` numérico, `status` igual a `Succeeded`, `isReplay` falso e
`output` com o saldo novo: `{"balance":1100}` num banco recém-criado.

**Exercício 3.** `200` com `authorizationCode` nulo e o saldo de agora, com o bloqueado: `{"balance":1100,"blocked":0}`
num banco recém-criado. A contagem dá `0`: a consulta não grava log nem pede chave, e roda numa transação
somente leitura.

**Exercício 4.** `422`, `code` igual a `61001`, `tag` igual a `AMOUNT.LIMIT`, `kind` igual a `Business` e
`source` igual a `wallet.sptDeposit`: a procedure devolveu a recusa em `pError`. O saldo não muda. O
depósito de zero volta `422` com `61006` `AMOUNT.INVALID` no campo `amount`: a procedure recusa valor menor ou
igual a zero antes de tocar no saldo.

**Exercício 5.** `status` igual a `Succeeded`, `transactionCode` igual a `1001`, `transactionTag` igual a
`WALLET.DEPOSIT` e `input` igual à entrada recebida. O `context` também traz o código, a tag, a fase `Single`
e as ações `Validate`, `Prepare` e `Confirm`. Dentro dele, `authorizationCode` é nulo: o motor monta o
cabeçalho antes da `CALL`, e o número nasce no `Open`, que o devolve em `pState`. O número é a própria chave da
linha.

**Exercício 6.** Com `banco2`, `200` e saldo 300: a mesma conta `001` é outra conta em outro tenant. Com
`banco9`, `500` com `49001` `SAMPLE.TENANTUNKNOWN`, tipo `System`: a recusa vem da porta de tenants da API de
exemplo, que usa um código próprio fora das faixas que o mapa de status conhece.

**Exercício 7.** Com `blocked`, `403` com `40302` `ACCESS.DENIED`, do motor, depois que o autorizador negou.
Sem `X-User`, `500` com `49002` `SAMPLE.USERREQUIRED`, da porta de identidade da API, pelo mesmo motivo do
exercício 6.

**Exercício 8.** O primeiro volta `500` com `40402` `CATALOG.MODEMISMATCH`: consulta roda por `QueryAsync`, e
não por `ExecuteAsync`. O segundo volta `500` com `40401` `CATALOG.CODENOTFOUND`. Os dois erros de catálogo
são do tipo `System`, e a API responde `500`: é a configuração que está errada, não o pedido do cliente, e
não há recurso fora do ar para justificar o `503`. O terceiro volta `404` sem corpo: a rota só aceita um
inteiro maior que zero, e a chamada nem chega ao motor.
