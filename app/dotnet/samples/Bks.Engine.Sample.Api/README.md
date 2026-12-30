# API de exemplo do Bks.Engine 2.0

Minimal API só para teste manual da superfície pública do motor. Não faz parte do pacote, e a identidade e a
autorização dela confiam no cabeçalho: não use como modelo de segurança.

## Subir

```bash
docker compose -p bkssample up -d     # PostgreSQL 18 em 127.0.0.1:5433, com o esquema do motor e a carteira
dotnet run --launch-profile Bks.Engine.Sample.Api   # API em http://localhost:5080
```

O contêiner roda os scripts de `app/sql/postgresql` e depois `Sql/900-sample.sql`, que cria a carteira, as
contas dos tenants `banco1` e `banco2` e as quatro linhas do catálogo. O banco aceita conexão sem senha e só
escuta em `127.0.0.1`. Para recomeçar do zero: `docker compose -p bkssample down -v`.

O contêiner só roda os scripts num volume vazio. O volume criado por uma versão anterior fica com as procedures
antigas: apague-o com o mesmo comando antes de subir.

O roteiro `Bks.Engine.Sample.Api.http` vai do depósito ao estorno, em 12 chamadas. A do estorno leva o número de
autorização devolvido pelo primeiro depósito.

## Cabeçalhos

| Cabeçalho | Vai para |
|---|---|
| `X-Tenant` | o tenant da sessão; a conexão vem de `Tenants` no `appsettings.json` |
| `X-User` | o usuário; `blocked` é recusado pelo autorizador |
| `X-Channel` | o canal; o padrão é `api` |
| `X-Approver`, `X-Device`, `X-Reference-Date`, `X-Correlation-Id` | o contexto da transação |
| `X-Agency` | o espaço do cliente, como `{"agency": "12"}` |
| `Idempotency-Key` | a chave das chamadas que gravam |

## Rotas

O `{code}` é o código numérico da transação, maior que zero.

| Rota | Chama |
|---|---|
| `POST /transactions/{code}` | `ExecuteAsync`: a gravação inteira, também na de duas fases |
| `POST /prepared/{code}` | `PrepareAsync`: a de duas fases fica preparada |
| `POST /queries/{code}` | `QueryAsync` |
| `POST /prepared/confirm?authorizationCode=&key=` | `ConfirmAsync`; informe um dos dois, ou os dois |
| `POST /prepared/undo?authorizationCode=&key=` | `UndoAsync` |
| `GET /prepared?limit=` | `ListPreparedAsync` |
| `POST /reversals/{code}/{authorizationCode}` | `ReverseAsync` |
| `GET /transactions?authorizationCode=&key=` | `FindTransactionAsync` |

## Erros

Na falha, o corpo traz `errors`, com `code`, `tag`, `kind`, `description` e `field`. O status HTTP sai do código:

| Erro | Status |
|---|---|
| entrada, chave ausente ou acima de 200 caracteres | 400 |
| acesso | 403 |
| transação não encontrada, nas duas fases ou no estorno | 404 |
| conflito de chave, duas fases e estorno | 409 |
| negócio | 422 |
| catálogo, procedure, etapa e banco | 500 |
| infraestrutura | 503 |

Em `Development`, que é o perfil de `dotnet run`, o corpo traz
também `source` e `stackTrace`; fora dele, os dois vêm nulos, porque expõem a estrutura interna. A consulta ao log,
`GET /transactions`, segue a mesma regra no erro gravado.

## As transações da carteira

| Código | Tag | Modo | O que mostra |
|---|---|---|---|
| 1001 | `WALLET.DEPOSIT` | fase única | reenvio pela chave, recusa de negócio para valor acima de 10000 ou menor ou igual a zero |
| 1002 | `WALLET.BALANCE` | consulta | sem log e sem chave |
| 1003 | `CARD.PAYMENT` | duas fases, com etapa em código | a preparação bloqueia e recusa valor menor ou igual a zero; a confirmação pede `acquirerCode` e debita o valor gravado na preparação; o desfazimento pede `reason`, pela validação em C#; o pós-processamento registra cada fase |
| 1004 | `WALLET.DEPOSIT.REVERSE` | estorno do depósito | lê a original no log pelo número de autorização |
