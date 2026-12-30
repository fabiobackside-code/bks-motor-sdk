# bks-motor-sdk

**O Bks.Engine executa transações de negócio como procedures do PostgreSQL, com log, idempotência e
isolamento por tenant.** É uma biblioteca .NET 10 que a aplicação referencia, e não um serviço: não tem host
próprio. Cada transação é uma linha no catálogo do banco. O motor confere o JSON de entrada contra o layout dessa
linha, roda as etapas em código que a aplicação registrou e manda uma `CALL` à procedure.

**A transação é do banco.** A procedure abre o log, faz o efeito, fecha o log e roda o `COMMIT`, tudo dentro da
mesma `CALL`. O motor não abre transação e não comita. Nenhum código C# roda com a transação de banco aberta, e
por isso a regra de saldo e de limite mora no SQL.

A versão corrente é a `2.0.0`, na tag `v2.0.0`. A `1.0.0` está na tag `v1.0.0` e no branch `dev-1.0.0`.

## O que o motor faz

| Operação | Método da sessão | O que acontece |
|---|---|---|
| gravação em fase única | `ExecuteAsync` | validação, log com a chave de idempotência, efeito e `COMMIT` numa `CALL` |
| validação sem gravar | `ValidateAsync` | a procedure roda só a validação, sem chave e sem log |
| preparação | `PrepareAsync` | a linha `TwoPhase` fica `Prepared`, à espera da decisão |
| decisão | `ConfirmAsync`, `UndoAsync` | confirma ou desfaz a preparada, pelo número de autorização ou pela chave |
| estorno | `ReverseAsync` | um código próprio do catálogo desfaz uma transação confirmada, uma única vez |
| consulta | `QueryAsync` | só leitura e sem log |
| leitura do log | `FindTransactionAsync`, `ListPreparedAsync` | a linha de uma transação e as preparadas abertas |

Com o catálogo em memória, uma gravação faz uma ida ao banco, e uma decisão faz duas. O reenvio com a mesma chave
devolve a mesma resposta e marca `IsReplay`, sem repetir o efeito.

A sessão resolve tenant, banco e identidade na abertura, e autoriza cada código. A leitura do log e a lista de
preparadas não passam pelo autorizador: a aplicação que expõe essas consultas controla o acesso.

O motor não chama sistema externo e não controla prazo. A perna externa da saga, o tempo de vida de uma
transação preparada e a conciliação são da aplicação.

## Instalar

A release `v2.0.0` do repositório traz dois arquivos da mesma versão:

| Arquivo | O que é |
|---|---|
| `Bks.Engine.2.0.0.nupkg` | o pacote da biblioteca, para .NET 10 |
| `bks-engine-sql-2.0.0.tar.gz` | os scripts do esquema `bks` e o README deles |

Publique o pacote no registro interno, ou use a pasta onde ele foi baixado como fonte local:

```bash
dotnet add package Bks.Engine --version 2.0.0 --source ./pacotes
```

No banco do tenant, rode os scripts de `postgresql/` em ordem de nome, no PostgreSQL 16 ou mais novo:

```bash
tar -xzf bks-engine-sql-2.0.0.tar.gz
for f in postgresql/*.sql; do psql -v ON_ERROR_STOP=1 -f "$f"; done
```

A instalação é repetível e não apaga dado. Quem vem da `2.0.0-rc.4` instala por cima do banco dela; o guia está
em `app/dotnet/MIGRATION.md`.

## Uma transação de ponta a ponta

A procedure de gravação segue um template de seis parâmetros. O depósito da API de exemplo, resumido:

```sql
CREATE OR REPLACE PROCEDURE wallet.sptDeposit(
    pHeader jsonb, pPayload jsonb, pRequest jsonb, INOUT pState jsonb, INOUT pOutput jsonb, INOUT pError jsonb)
LANGUAGE plpgsql AS $$
BEGIN
    CALL bks.spxTransactionOpen(pHeader, pRequest, pState, pOutput, pError);
    IF pState->>'outcome' = 'Run' THEN
        BEGIN
            -- Validate confere valor e conta; Prepare soma o valor ao saldo e preenche pOutput.
            -- A recusa de negócio preenche pError e levanta BKS01, que desfaz o efeito.
            IF pError IS NOT NULL THEN
                RAISE EXCEPTION USING ERRCODE = 'BKS01';
            END IF;
        EXCEPTION WHEN SQLSTATE 'BKS01' THEN
            pState := pState || '{"outcome":"Refused"}';
        END;
        CALL bks.spxTransactionClose(pHeader, pRequest, pState, pOutput, pError);
    END IF;
    COMMIT;
END $$;
```

`Open` grava a chave no log e diz em `pState` se o efeito roda ou se é reenvio. `Close` grava o desfecho. O
corpo inteiro, com as ações `Validate` e `Prepare`, está em `app/sql/README.md`.

A linha do catálogo liga o código à procedure e aos layouts de entrada e de saída:

```sql
CALL bks.spxCatalogRegister(1001, 'WALLET.DEPOSIT', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'),
    bks.fcnLayout('balance decimal'));
```

O registro recusa a procedure fora do template. Antes de publicar, `SELECT * FROM bks.fcnCatalogDefects()`
precisa voltar vazio.

A aplicação registra o motor, abre a sessão e executa pelo código:

```csharp
services.AddBksEngine(engine => engine
    .UsePostgreSql()
    .SourceSystem("api-pagamentos")
    .Tenants<TenantDirectory>()
    .Identity<TokenIdentityResolver>()
    .Authorization<RoleAuthorizer>());

var opened = await engine.OpenSessionAsync(new BksSessionRequest
{
    TenantId = "banco1", UserId = operatorId, Channel = "caixa",
}, ct);
await using var session = opened.Value!;

var result = await session.ExecuteAsync(1001,
    BksPayload.Parse("""{"account":"001","amount":150.00}"""), idempotencyKey, ct);
// result.Value.Output traz {"balance": ...}; result.Value.AuthorizationCode, o número de autorização
```

Um JSON que não bate com o layout volta como erro de entrada, com um erro por campo, sem chegar ao banco. A
recusa de negócio volta com o código de 61000 a 69999 que a procedure pôs em `pError`.

Quando a conexão cai ou o tempo esgota depois do envio, a resposta é `50103` `DATABASE.OUTCOMEUNKNOWN`: o
`COMMIT` pode ter acontecido. Reenvie com a mesma chave, e o motor devolve o que ficou gravado.

## Rodar

Os testes sobem um PostgreSQL 18 pelo Testcontainers, então o Docker precisa estar no ar:

```bash
cd app/dotnet
dotnet build Bks.Engine.slnx
dotnet test --solution Bks.Engine.slnx
```

Os scripts SQL têm uma suíte própria em `app/sql/test/`, que roda no `psql` sem o motor.

Para testar à mão, a API de exemplo sobe com o banco em contêiner:

```bash
cd app/dotnet/samples/Bks.Engine.Sample.Api
docker compose -p bkssample up -d
dotnet run --launch-profile Bks.Engine.Sample.Api   # http://localhost:5080
```

O roteiro `Bks.Engine.Sample.Api.http` vai do depósito ao estorno, passando por reenvio, consulta, preparação,
confirmação e desfazimento. A API confia nos cabeçalhos para identidade e autorização; ela não é modelo de
segurança.

## Onde está cada coisa

| Para | Leia |
|---|---|
| usar o motor | `app/dotnet/README.md` |
| entender as regras que o código garante | `app/dotnet/ARCHITECTURE.md` |
| ver o que mudou em cada versão | `app/dotnet/CHANGELOG.md` |
| migrar do 1.0.0 ou de uma prévia do 2.0 | `app/dotnet/MIGRATION.md` |
| instalar o esquema e escrever a procedure | `app/sql/README.md` e os scripts de `app/sql/postgresql/` |
| testar à mão | `app/dotnet/samples/Bks.Engine.Sample.Api/README.md` |
| ver a arquitetura em diagrama | `outputs/ARCH-bks-motor-sdk.md` e `outputs/arquitetura/` |
| aprender a usar, módulo a módulo | `outputs/treinamento/index.html` |
| apresentar o motor | `outputs/apresentacoes/` |

## Estrutura

| Pasta | O que tem |
|---|---|
| `app/dotnet/` | o motor em `src/Bks.Engine`, os testes em `src/Bks.Engine.Tests` e a API de exemplo em `samples/` |
| `app/sql/postgresql/` | o esquema `bks`: tabelas, catálogo, log e as rotinas que a procedure de negócio chama |
| `app/sql/test/` | a suíte dos scripts SQL, em `psql` |
| `outputs/` | arquitetura em diagrama, treinamento e apresentações |
