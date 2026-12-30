# bks-motor-sdk

**O Bks.Engine executa transações de negócio como procedures do PostgreSQL, com log, idempotência e
isolamento por tenant.** É uma biblioteca .NET 10 que a aplicação referencia, e não um serviço: não tem host
próprio. Cada transação é uma linha no catálogo do banco. O motor confere o JSON de entrada contra o layout
daquela linha, roda as etapas em código que a aplicação registrou e chama a procedure. A procedure abre o log,
faz o efeito, fecha o log e roda o `COMMIT`: a transação é do banco.

A versão corrente é a `2.0.0`, na tag `v2.0.0`. A `1.0.0` está na tag `v1.0.0` e no branch `dev-1.0.0`.

## O que o motor faz

- **Sessão por tenant.** Tenant, banco e identidade são resolvidos ao abrir a sessão, e não no registro do
  motor.
- **Fase única.** Validação, log com a chave de idempotência, efeito e `COMMIT`, numa `CALL` só. Com o catálogo
  em memória, uma gravação faz uma ida ao banco.
- **Consulta.** Somente leitura e sem log.
- **Duas fases para a saga da aplicação.** O motor prepara agora; a aplicação confirma ou desfaz depois,
  informando o número de autorização ou a chave de idempotência.
- **Estorno.** Um código próprio do catálogo desfaz uma transação confirmada, uma única vez.
- **Contexto da transação.** Usuário, canal, data de referência, correlação e um espaço livre da aplicação
  chegam à procedure e a cada etapa.

A leitura de uma transação do log e a lista de preparadas não passam pelo autorizador: a aplicação que expõe essas
consultas controla o acesso.

O motor não chama sistema externo e não controla prazo. A perna externa da saga, o tempo de vida de uma
transação preparada e a conciliação são da aplicação.

## Como uma transação chega ao banco

A transação nasce por uma linha no catálogo, com um código numérico e uma tag que a descreve:

```sql
CALL bks.spxCatalogRegister(1001, 'WALLET.DEPOSIT', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'),
    bks.fcnLayout('balance decimal'));
```

A aplicação abre a sessão e executa pelo código:

```csharp
var opened = await engine.OpenSessionAsync(new BksSessionRequest
{
    TenantId = "banco1", UserId = operatorId, Channel = "caixa",
}, ct);
await using var session = opened.Value!;

var result = await session.ExecuteAsync(1001,
    BksPayload.Parse("""{"account":"001","amount":150.00}"""), idempotencyKey, ct);
// result.Value.Output traz {"balance": ...}; result.Value.AuthorizationCode, o número de autorização
```

Um JSON que não bate com o layout volta como erro de entrada, com um erro por campo, sem chegar à procedure.
O reenvio com a mesma chave devolve a mesma resposta e marca `IsReplay`.

## Rodar

Os testes sobem um PostgreSQL 18 pelo Testcontainers, então o Docker precisa estar no ar:

```bash
cd app/dotnet
dotnet build Bks.Engine.slnx
dotnet test --solution Bks.Engine.slnx
```

Para testar à mão, a API de exemplo sobe com o banco em contêiner:

```bash
cd app/dotnet/samples/Bks.Engine.Sample.Api
docker compose -p bkssample up -d
dotnet run --launch-profile Bks.Engine.Sample.Api   # http://localhost:5080
```

O roteiro das chamadas está em `Bks.Engine.Sample.Api.http`. A API confia nos cabeçalhos para identidade e
autorização; ela não é modelo de segurança.

## Onde está cada coisa

| Para | Leia |
|---|---|
| usar o motor | `app/dotnet/README.md` |
| entender as regras que o código garante | `app/dotnet/ARCHITECTURE.md` |
| ver o que mudou em cada versão | `app/dotnet/CHANGELOG.md` |
| migrar do 1.0.0 ou de uma prévia do 2.0 | `app/dotnet/MIGRATION.md` |
| instalar o esquema do banco | `app/sql/README.md` e os scripts de `app/sql/postgresql/` |
| testar à mão | `app/dotnet/samples/Bks.Engine.Sample.Api/README.md` |
| ver a arquitetura em diagrama | `outputs/ARCH-bks-motor-sdk.md` e `outputs/arquitetura/` |
| aprender a usar, módulo a módulo | `outputs/treinamento/index.html` |
| apresentar o motor | `outputs/apresentacoes/` |

O material do 1.0.0 está na tag `v1.0.0` e no branch `dev-1.0.0`.

## Estrutura

| Pasta | O que tem |
|---|---|
| `app/dotnet/` | o motor em `src/Bks.Engine`, os testes em `src/Bks.Engine.Tests` e a API de exemplo em `samples/` |
| `app/sql/postgresql/` | o esquema `bks`: tabelas, catálogo, log e as rotinas que a procedure de negócio chama |
| `outputs/` | arquitetura em diagrama, treinamento e apresentações |
