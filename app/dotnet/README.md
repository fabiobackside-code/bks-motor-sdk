# Bks.Engine 2.0

Motor de transações multitenant sobre procedures do PostgreSQL. Versão atual: `2.0.0-rc.5`.

| Documento | Para quê |
|---|---|
| este README | usar o motor |
| `ARCHITECTURE.md` | as regras que o código garante e por quê |
| `CHANGELOG.md` | o que entrou e o que saiu em cada versão |
| `MIGRATION.md` | migrar do 1.0.0 |
| `samples/Bks.Engine.Sample.Api` | testar à mão, com PostgreSQL em contêiner |

## O que já faz

- Sessão por tenant: tenant, banco e identidade são resolvidos ao abrir a sessão, e não no registro.
- Transação em fase única: validação, log com chave, procedure e um commit.
- Consulta em somente leitura, sem log.
- Catálogo por código numérico, com uma tag de descrição, a versão 1 ativa desde o registro e conferência do JSON
  pelo layout.
- Etapas em código, na ordem fixa do motor, em toda fase.
- Contrato do cliente, para procedures que já têm outra assinatura.
- Contexto da transação: um conjunto fixo do motor e um espaço do cliente, levados à procedure e às etapas.
- Número de autorização em toda transação gravada.
- Duas fases para a saga do cliente: preparar agora, confirmar ou desfazer depois.
- Estorno de transação confirmada, por um código próprio do catálogo.

## O que não faz

- Chamar sistema externo. A perna externa, o prazo da preparada e a conciliação são da aplicação.
- Exportar telemetria. A fonte `Bks.Engine` emite spans e a medida `bks.transaction.duration`; ligue o
  exportador na aplicação. Nenhum valor de campo entra na telemetria.
- Migrar o log do 1.0.0.

## Instalar o banco

Rode os arquivos de `app/sql/postgresql` em ordem de nome. Depois registre cada transação:

```sql
CALL bks.spxCatalogRegister(1001, 'WALLET.DEPOSIT', 1, 'SinglePhase', 'wallet.sptDeposit',
    bks.fcnLayout('account text(20), amount decimal'),
    bks.fcnLayout('balance decimal'));

-- da versão 2 em diante, e para voltar atrás
CALL bks.spxCatalogActivate(1001, 2);
```

O código é um inteiro maior que zero e, com a versão, é a chave do catálogo. A tag (`WALLET.DEPOSIT`) é
obrigatória, serve só para leitura humana, não tem formato nem unicidade e não localiza a linha. O motor a leva
ao contexto, ao log e à telemetria. O banco criado por uma prévia anterior à `2.0.0-rc.4` precisa ser recriado: o
log ganhou a coluna `decisionSensitiveDigest` e não há migração de dados.

O campo marcado `optional` no layout pode faltar ou vir nulo.

O tempo limite da linha (`pTimeoutSeconds`) cancela a procedure no servidor. O cancelamento abre uma conexão
nova ao mesmo host da conexão principal: use um host que o banco atenda, como `127.0.0.1` para um contêiner
publicado só em IPv4. Se o cancelamento não chega, o Npgsql espera mais 2 segundos, e a procedure que termina
nesse intervalo passa como sucesso. A trava e a conclusão da decisão das duas fases usam o mesmo tempo limite.

## Usar

```csharp
services.AddBksEngine(engine => engine
    .UsePostgreSql()
    .SourceSystem("api-pagamentos")
    .Tenants<TenantDirectory>()
    .Identity<TokenIdentityResolver>()
    .Authorization<RoleAuthorizer>());

var opened = await engine.OpenSessionAsync(new BksSessionRequest
{
    TenantId = "banco1",
    UserId = operatorId,
    Channel = "caixa",
    ApproverId = supervisorId,
    DeviceId = terminal,
    ReferenceDate = accountingDate,
    CorrelationId = correlationId,
    Custom = BksPayload.From(new { agency = 12, post = 3 }),
}, ct);

await using var session = opened.Value!;
var result = await session.ExecuteAsync(1001, BksPayload.Parse(json), idempotencyKey, ct);
// result.Value.AuthorizationCode é o número de autorização da transação
```

A identidade e o tenant, que a sua aplicação cria, usam inicializador de objeto. `TenantId` e `UserId` são
obrigatórios na identidade; `TenantId` e `ConnectionString`, no tenant:

```csharp
new BksIdentity { TenantId = tenantId, UserId = userId }
new BksTenant { TenantId = tenantId, ConnectionString = new BksSecret(connection), SensitiveKey = new BksSecret(hmacKey) }
```

`BksReply`, `BksLogEntry` e `BksPreparedEntry` vêm do motor, e têm construtor público sem parâmetros e
propriedades `init`. Com isso, a sua aplicação escreve um dublê da sessão, testa o próprio pós-processamento e
desserializa uma linha do log:

```csharp
var reply = new BksReply { Output = BksPayload.Parse(json), AuthorizationCode = 42 };
var entry = JsonSerializer.Deserialize<BksLogEntry>(json);
```

A sessão é descartada com `await using`. O contêiner de injeção de dependência pode ser descartado de forma
assíncrona ou síncrona.

## Contexto da transação

A cada chamada, o motor monta um `BksTransactionContext`. A procedure o recebe inteiro em `pHeader`, e as
etapas em código, em `BksStepContext.Transaction`.

| Campo do cabeçalho | De onde vem |
|---|---|
| `tenantId`, `userId` | a identidade confirmada na abertura da sessão |
| `approverId`, `channel`, `deviceId`, `referenceDate`, `correlationId` | o `BksSessionRequest`; sem correlação, o motor gera uma |
| `sourceSystem` | `SourceSystem(...)` no registro; o padrão é o nome do assembly de entrada |
| `transactionCode` (número), `transactionTag`, `version` | a linha do catálogo |
| `phase` | `Single`, `Query`, `Prepare`, `Confirm` ou `Undo` |
| `idempotencyKey` | a chamada que grava; na decisão, a da preparação |
| `authorizationCode` | o número de autorização; nulo antes do registro e na consulta |
| `reversesAuthorizationCode` | a original, no estorno |
| `traceId`, `spanId` | o span corrente; nulos sem ouvinte |
| `startedAt` | o momento em que o motor montou o contexto |
| `custom` | o `Custom` da sessão, sem interpretação |

O log grava o contexto na coluna `context`, sem o `custom`. O que vai no espaço do cliente não entra no log,
salvo se a procedure o devolver na saída.

## Número de autorização e chave de idempotência

A chave de idempotência vem de quem chama e marca a mensagem: o reenvio com a mesma chave devolve a mesma
resposta, sucesso ou erro. O número de autorização é o número sequencial (NSU) que o log dá à transação
gravada. Os dois ficam na mesma linha do log, e qualquer um deles localiza a transação. A chave tem até 200
caracteres; acima disso, a chamada devolve `40203` `KEY.TOOLONG` sem ir ao banco. Esse erro e o `40201`
`KEY.REQUIRED` voltam antes de o span ser aberto: não aparecem nos spans nem na medida de duração.

```csharp
BksTransactionLocator.ByCode(authorizationCode)
BksTransactionLocator.ByKey(idempotencyKey)          // no canal da sessão
new BksTransactionLocator(authorizationCode, idempotencyKey)   // os dois precisam ser da mesma transação

var log = await session.FindTransactionAsync(BksTransactionLocator.ByKey(idempotencyKey), ct);
```

## Etapas em código

A linha do catálogo leva `pRequiresCode => true`. A aplicação que não registrou as etapas recusa a chamada, e o
código zero ou negativo no registro recusa a subida. O record tipado leva o código em `[BksCode(1001)]`.

```csharp
.Transaction(1005, t => t
    .Step<PaymentValidationStep>()
    .Step<PaymentNotifyStep>())
```

| Herde de | Etapa | Regra |
|---|---|---|
| `BksPreProcessingStep` | [10] | completa a entrada; roda também no reenvio |
| `BksValidationStep` | [20] | só olha a entrada; roda também no reenvio |
| `BksProcessingStep` | [40] | efeito de negócio, na conexão da transação; pode chamar a procedure com `CallProcedureAsync` |
| `BksPostProcessingStep` | [50] | depois do commit, uma vez, só no sucesso; a falha marca `PostProcessingFailed` |

Na etapa [40], erro `Business` desfaz o efeito e fica no log. Outro tipo de erro, ou uma exceção, desfaz tudo e
libera a chave. A exceção que não é do banco chega a quem chamou.

A transação de banco é do motor: a etapa não faz `COMMIT` nem `ROLLBACK`. O `COMMIT` é barrado pelo banco, na
gravação, na confirmação e no desfazimento. Como o `COMMIT` barrado encerra a transação, a chamada devolve
`40411` `STEP.TRANSACTIONENDED`, nada do motor é gravado e a preparada continua preparada.

Se a etapa engole esse erro, ou faz `ROLLBACK`, e depois devolve um resultado, chama a procedure ou lança exceção, a
chamada devolve
`40411` `STEP.TRANSACTIONENDED`, com o nome da classe em `Source`, e o span leva o evento `bks.transaction.ended`. O log da
transação não é gravado e a preparada continua preparada. **O que a etapa gravou depois de encerrar a transação
pode ter ficado fora do log, já confirmado no banco**: confira e acerte à mão antes de reenviar. Quando a etapa
lança exceção depois de encerrar a transação, o erro traz o stack trace dela e o span fica com status de erro.

A queda da conexão durante a etapa não é transação encerrada por ela. A chamada devolve o erro de
`Infrastructure` que a etapa recebeu ou, se não houver, `50101` `DATABASE.FAILURE`, sem o evento
`bks.transaction.ended`. Nada do motor é gravado, e o reenvio com a mesma chave refaz.

Sem procedure, registre a linha com `NULL` no lugar do nome dela.

## Contrato do cliente

```csharp
public sealed class OldContract : BksTransactionContract
{
    public override string Name => "WALLET.OLD";
    public override IReadOnlyList<BksProcedureParameter> Write(BksProcedureRequest request) => ...;   // request.Context e request.Payload
    public override BksProcedureReply Read(IReadOnlyDictionary<string, object?> outputs) => ...;
}

.Contract<OldContract>()   // no catálogo: pContract => 'WALLET.OLD'
```

O motor não confere a assinatura dessas procedures. A que faz o próprio commit é barrada pelo PostgreSQL.

## Duas fases

O motor não chama nada de fora e não controla prazo. A saga da sua aplicação prepara o efeito interno, faz o
que precisa no externo e depois confirma ou desfaz. Quando a sessão do canal vence, é o canal que chama o
desfazimento.

```sql
CALL bks.spxCatalogRegister(1003, 'CARD.PAYMENT', 1, 'TwoPhase', 'wallet.sptReserve',
    bks.fcnLayout('account text(20), amount decimal, reason text(20) optional'),
    bks.fcnLayout('balance decimal, blocked decimal'));
```

As três fases usam o mesmo layout: quem chama passa o conjunto inteiro toda vez, e o campo que só ganha valor
depois vai nulo na preparação. O campo preenchido na preparação fica fixo: a decisão que o muda ou o tira é
recusada com `TWOPHASE.CONFLICT`, com o nome do campo, antes de qualquer etapa. O campo sensível fica fora
dessa comparação, e conferi-lo é da procedure. A mesma procedure atende as três fases, e o cabeçalho diz qual. Na decisão,
`pPayload` é a entrada nova; a da preparação a procedure lê no log, pelo `authorizationCode` do cabeçalho.

```csharp
var prepared = await session.ExecuteAsync(1003, BksPayload.Parse(json), idempotencyKey, ct);
// prepared.Value.Status == BksTransactionStatus.Prepared

var target = BksTransactionLocator.ByCode(prepared.Value.AuthorizationCode!.Value);
var decided = approved
    ? await session.ConfirmAsync(target, BksPayload.Parse(confirmJson), ct)
    : await session.UndoAsync(target, BksPayload.Parse(undoJson), ct);
```

Toda etapa em código roda em toda fase, na ordem de sempre, e lê a fase em `context.Phase`. O desfazimento
passa por todas as etapas, e cada uma desfaz o que fez na preparação: o processamento que somou ao limite do
dia na preparação subtrai no desfazimento. O pós-processamento roda depois do commit de cada fase.

| Situação | Resposta |
|---|---|
| a mesma decisão de novo, com a mesma entrada e o mesmo usuário | a saída da primeira decisão, com `IsReplay` |
| a mesma decisão de novo, com outra entrada, inclusive no campo sensível | `TWOPHASE.CONFLICT` |
| a mesma decisão de novo, por outro usuário | `TWOPHASE.CONFLICT` |
| decisão que muda ou tira um campo preenchido na preparação | `TWOPHASE.CONFLICT`, com o nome do campo |
| desfazer a confirmada | `TWOPHASE.ALREADYCONFIRMED`; o caminho é o estorno |
| confirmar a desfeita | `TWOPHASE.ALREADYUNDONE` |
| decidir a transação de fase única | `TWOPHASE.NOTPREPARED` |
| recusa de negócio ou de validação na decisão | o erro volta, e a preparada continua preparada |
| reenvio da preparação | a primeira resposta, com o estado atual |
| localizador de outro tenant, ou número e chave de transações diferentes | `TWOPHASE.NOTFOUND` |
| corpo que não é objeto JSON na decisão | `INPUT.NOTJSON` |

Decide qualquer identidade do tenant que o autorizador libere para o código, como o webhook ou o Worker com
conta de serviço. O log grava quem preparou (`UserId`), quem decidiu (`DecidedBy`), e a entrada, a saída e o
contexto da decisão. Decisões simultâneas sobre a mesma preparada dão um desfecho só.

Para achar preparadas esquecidas, por exemplo quando o canal caiu antes de desfazer, liste as abertas e
aplique a sua regra de idade:

```csharp
var open = await session.ListPreparedAsync(limit: 100, ct);   // da mais antiga para a mais nova
```

## Quem lê o log e as preparadas

`FindTransactionAsync` não passa pelo autorizador: o motor filtra só pelo tenant da sessão. A aplicação que
expõe essa leitura controla o acesso, porque a linha traz entrada, contexto e chave, e o número de autorização é
sequencial. `ListPreparedAsync` também lê só pelo tenant, sem o autorizador; a aplicação que a expõe controla o
acesso do mesmo modo.

## Estorno

O estorno é outra linha do catálogo, de fase única, que declara o código que estorna. A procedure recebe
`reversesAuthorizationCode` no cabeçalho e lê a original no log.

```sql
CALL bks.spxCatalogRegister(1004, 'WALLET.DEPOSIT.REVERSE', 1, 'SinglePhase', 'wallet.sptDepositReverse',
    bks.fcnLayout('reason text(20) optional'), bks.fcnLayout('balance decimal'),
    pReverses => 1001);
```

```csharp
var reversed = await session.ReverseAsync(1004, originalAuthorizationCode, BksPayload.Parse("{}"), idempotencyKey, ct);
```

A original precisa existir no tenant, ser do código numérico declarado e estar confirmada. Cada original tem um
estorno só (`REVERSAL.ALREADYREVERSED`); o estorno recusado por negócio não conta. O código de estorno não
roda por `ExecuteAsync`, e `ReverseAsync` não roda código comum: os dois casos dão `CATALOG.MODEMISMATCH`.

## Erros

Toda chamada devolve `BksResult<T>`. Na falha, `Errors` traz um ou mais `BksError`, com o código numérico, a tag
em texto estável, o tipo e a descrição. O campo, a origem e o stack trace vêm quando há.

```csharp
public sealed record BksError(
    int Code, string Tag, BksErrorKind Kind, string Description, string? Field = null, string? Source = null, string? StackTrace = null)
{
    public long? AuthorizationCode { get; init; }   // só no 40412
}
```

| Tipo | Faixa | O que é |
|---|---|---|
| `Business` | 60000 a 69999 | o erro que o usuário entende e que tem relação com o negócio; o motor reserva 60000 a 60999, e a procedure e as etapas usam 61000 a 69999 |
| `System` | 40000 a 49999 | os demais: entrada fora do layout, chave, acesso, catálogo, duas fases, estorno e defeito |
| `Infrastructure` | 50000 a 59999 | só o recurso indisponível ou a falha dele: banco fora, conexão caída, tempo esgotado |

Leia o erro pelo código ou pela tag, e classifique pelo tipo. Os códigos do motor estão em `BksErrorCodes`, com o
número e a tag lado a lado: `BksErrorCodes.KeyConflict` vale `40202`, e `BksErrorCodes.KeyConflictTag` vale
`KEY.CONFLICT`.

A origem diz de onde o erro veio:

- **o motor:** `Bks.Engine`;
- **a recusa da procedure:** o nome dela;
- **um erro no retorno da procedure:** o nome dela, o SQLSTATE e os metadados do banco que não levam valor: a
  tabela, a coluna e a restrição. O texto da mensagem não sai, porque a procedure pode pôr valor de campo nele; ele
  fica no log do próprio PostgreSQL;
- **a recusa de uma etapa em código:** o nome da classe.

O stack trace vem só no erro nascido de exceção. Uma API que repassa o erro inteiro expõe a estrutura interna:
filtre `Source` e `StackTrace` antes de responder ao usuário final.

A procedure recusa preenchendo `pError` com o código, a tag e a descrição:

```sql
pError := '{"code": 61001, "tag": "BALANCE.INSUFFICIENT", "description": "Saldo insuficiente.", "field": "amount"}';
```

O `pError` sem código, sem tag ou sem descrição, ou com o código fora de 61000 a 69999, é `40407`
`CATALOG.REFUSALINVALID`. A saída da procedure, ou da etapa em código, que não é objeto JSON é `40410`
`CATALOG.OUTPUTINVALID`, tipo Sistema, e tudo é desfeito. O mesmo código vem quando a procedure do contrato do
motor não devolve `pOutput` e `pError`.

O `40410` significa que **nada foi gravado**. Na chamada tipada, a saída que não converte para o `TResponse` é
`40412` `CATALOG.RESPONSEUNREADABLE`, tipo Sistema. Nesse caso **a transação existe**: o erro traz o número dela em
`AuthorizationCode`. Não a trate como desfeita e não reenvie com chave nova, porque isso grava a transação duas
vezes; leia o log pelo número.

O JSON de entrada com chave repetida, como `{"amount":1,"amount":2}`, é `40101` `INPUT.NOTJSON`. O nome de um campo
desconhecido volta em `Field`, mas não vai à telemetria.

A etapa em código recusa com `BksError.Business(61002, "REASON.REQUIRED", "...")`.

## Campo sensível e reenvio

O campo marcado `sensitive` no layout não vai ao log. Para o reenvio com outro valor nele não passar como
reenvio, o motor guarda o HMAC (Hash-based Message Authentication Code) SHA-256 dos campos sensíveis, com uma
chave por tenant. O cálculo inclui o tenant, o canal, a chave de idempotência, o usuário e o código da transação. O reenvio legítimo
repete esses valores e dá o mesmo resumo; duas transações diferentes com o mesmo valor no campo sensível dão resumos
diferentes. Na decisão das duas fases, o resumo inclui o tenant, o número de autorização, a decisão, o usuário e o
código, e a confirmação repetida com outro PIN (Personal Identification Number) dá `40505` `TWOPHASE.CONFLICT`. O
diretório de tenants entrega a chave em `BksTenant.SensitiveKey`:

```csharp
return BksResult<BksTenant>.Success(new BksTenant
{
    TenantId = tenantId, ConnectionString = new BksSecret(connection), SensitiveKey = new BksSecret(hmacKey),
});
```

A mesma chave com outro PIN dá `40202` `KEY.CONFLICT`. Sem a chave do tenant,
a gravação de transação com campo sensível é `40406` `CATALOG.SENSITIVEKEYMISSING`. A confirmação e o
desfazimento de linha com campo sensível também exigem a chave de HMAC do tenant, e sem ela dão o mesmo erro. A
transação sem campo sensível não exige a chave.

## Testar

`dotnet test` sobe um PostgreSQL 18 em contêiner. Para usar um banco já existente, defina `BKSENGINETESTDB` com a conexão de um usuário que possa criar bancos.
